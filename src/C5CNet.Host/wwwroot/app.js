import { createTieredPatcher, normalizeCatalog, SLOW_PATCH_INTERVAL_MS } from "/widgets.js";
import { renderFlightView } from "/views/flight.js";
import { renderTurretView } from "/views/turret.js";
import { renderMiningView } from "/views/mining.js";
import { renderSalvageView } from "/views/salvage.js";
import { renderOnFootView } from "/views/onfoot.js";
import {
  captureTabLayout,
  renderPresetToolbar,
  resolveActivePreset
} from "/views/layout-editor.js";
import { renderStreamDeckPanel } from "/views/streamdeck.js";

const isDesktop = Boolean(window.chrome && window.chrome.webview);
const VALID_TABS = ["onfoot", "flight", "turret", "mining", "salvage"];
const LAN_TOKEN_STORAGE_KEY = "c5cnet.lanToken";

const urlParams = new URLSearchParams(window.location.search);
const initialTabParam = (urlParams.get("tab") || "").toLowerCase();
const isPopout = urlParams.get("popout") === "1";

if (isPopout) {
  document.body.classList.add("popout-mode");
}

function readStoredLanToken() {
  if (isDesktop) return null;
  try {
    return window.sessionStorage.getItem(LAN_TOKEN_STORAGE_KEY) || null;
  } catch {
    return null;
  }
}

function persistLanToken(token) {
  if (isDesktop) return;
  try {
    if (token) {
      window.sessionStorage.setItem(LAN_TOKEN_STORAGE_KEY, token);
    } else {
      window.sessionStorage.removeItem(LAN_TOKEN_STORAGE_KEY);
    }
  } catch {
    // Ignore storage unavailability in private contexts.
  }
}

const state = {
  isDesktop,
  activeTab: VALID_TABS.includes(initialTabParam) ? initialTabParam : "onfoot",
  isPopout,
  connectionState: "DISCONNECTED",
  lastHandledBadge: null,
  autoCollapseOnLivePending: true,
  statusDetail: null,
  frame: null,
  hasPassphrase: false,
  actions: [],
  actionsStatus: null,
  catalogMap: normalizeCatalog([]),
  detectedRole: null,
  autoRoleSwitchEnabled: false,
  suggestedPresets: [],
  userPresets: [],
  activePresetId: null,
  editLayoutMode: false,
  draftLayoutsByTab: {},
  pairingPin: null,
  pairedClientCount: 0,
  lanToken: readStoredLanToken(),
  lanEnabled: false,
  lanPort: 8080,
  localUrl: null,
  lanUrl: null,
  lanQrSvg: null,
  serverWarning: null
};

const tieredPatcher = createTieredPatcher(SLOW_PATCH_INTERVAL_MS);

let nextRequestId = 1;
const pendingRequests = new Map();

const els = {
  modeLabel: document.getElementById("mode-label"),
  tabFlight: document.getElementById("tab-flight"),
  tabTurret: document.getElementById("tab-turret"),
  tabMining: document.getElementById("tab-mining"),
  tabSalvage: document.getElementById("tab-salvage"),
  tabOnFoot: document.getElementById("tab-onfoot"),
  viewFlight: document.getElementById("view-flight"),
  viewTurret: document.getElementById("view-turret"),
  viewMining: document.getElementById("view-mining"),
  viewSalvage: document.getElementById("view-salvage"),
  viewOnFoot: document.getElementById("view-onfoot"),
  roleBadge: document.getElementById("role-badge"),
  btnAutoRole: document.getElementById("btn-auto-role"),
  btnEditLayout: document.getElementById("btn-edit-layout"),
  btnPopout: document.getElementById("btn-popout"),
  btnLanUnlock: document.getElementById("btn-lan-unlock"),
  btnLanLock: document.getElementById("btn-lan-lock"),
  presetBar: document.getElementById("preset-manager-bar"),
  badge: document.getElementById("connection-badge"),
  drawerToggle: document.getElementById("drawer-toggle"),
  drawer: document.getElementById("desktop-drawer"),
  passphraseInput: document.getElementById("passphrase-input"),
  passphraseStatus: document.getElementById("passphrase-status"),
  passphraseAuthError: document.getElementById("passphrase-auth-error"),
  btnPaste: document.getElementById("btn-paste-passphrase"),
  btnSave: document.getElementById("btn-save-passphrase"),
  btnClear: document.getElementById("btn-clear-passphrase"),
  btnSnapshot: document.getElementById("btn-export-snapshot"),
  toggleLan: document.getElementById("toggle-lan"),
  pairingPin: document.getElementById("pairing-pin"),
  pairedCount: document.getElementById("paired-count"),
  btnRotatePin: document.getElementById("btn-rotate-pin"),
  btnRevokeDevices: document.getElementById("btn-revoke-devices"),
  streamDeckPanel: document.getElementById("streamdeck-panel"),
  serverWarning: document.getElementById("server-warning"),
  lanInfo: document.getElementById("lan-info"),
  lanQr: document.getElementById("lan-qr"),
  lanUrl: document.getElementById("lan-url"),
  lanPinModal: document.getElementById("lan-pin-modal"),
  lanPinInput: document.getElementById("lan-pin-input"),
  lanPinError: document.getElementById("lan-pin-error"),
  btnLanPinSubmit: document.getElementById("btn-lan-pin-submit"),
  btnLanPinCancel: document.getElementById("btn-lan-pin-cancel"),
  feedback: document.getElementById("bridge-feedback")
};

function getViewElement(tabName) {
  if (tabName === "turret") return els.viewTurret;
  if (tabName === "mining") return els.viewMining;
  if (tabName === "salvage") return els.viewSalvage;
  if (tabName === "onfoot") return els.viewOnFoot;
  return els.viewFlight;
}

function sendBridgeCommand(command, payload = undefined) {
  if (!isDesktop) {
    return Promise.reject(new Error("Desktop bridge is not available in LAN mode."));
  }

  const id = String(nextRequestId++);
  return new Promise((resolve, reject) => {
    pendingRequests.set(id, { resolve, reject });
    window.chrome.webview.postMessage({ id, command, payload });
  });
}

function setFeedback(text) {
  if (!els.feedback) return;
  const msg = text ? String(text).trim() : "";
  els.feedback.textContent = msg;
  els.feedback.classList.toggle("hidden", msg.length === 0);
}

function setDrawerOpen(open) {
  if (!els.drawer || !els.drawerToggle) return;
  const actualOpen = isDesktop && Boolean(open);
  els.drawer.classList.toggle("hidden", !actualOpen);
  els.drawerToggle.setAttribute("aria-expanded", String(actualOpen));
}

function isDrawerOpen() {
  return Boolean(els.drawer && !els.drawer.classList.contains("hidden"));
}

function normalizeBadge(rawState) {
  const value = String(rawState || "DISCONNECTED").toUpperCase();
  if (value === "LIVE" || value === "CONNECTEDLIVE") return "LIVE";
  if (value === "CONNECTING") return "CONNECTING";
  if (value === "AUTH REQUIRED" || value === "AUTHFAILED") return "AUTH REQUIRED";
  return "DISCONNECTED";
}

function resolvePresetForRole(roleText) {
  if (!roleText) return null;
  const r = String(roleText).trim().toLowerCase();
  const userPresets = Array.isArray(state.userPresets) ? state.userPresets : [];
  const suggestedPresets = Array.isArray(state.suggestedPresets) ? state.suggestedPresets : [];
  return (
    userPresets.find((p) => String(p.roleKey || "").trim().toLowerCase() === r) ||
    suggestedPresets.find((p) => String(p.roleKey || "").trim().toLowerCase() === r) ||
    null
  );
}

function resolveTabForRole(roleText) {
  if (!roleText) return null;
  const matchedPreset = resolvePresetForRole(roleText);
  if (matchedPreset && VALID_TABS.includes(matchedPreset.tab)) {
    return matchedPreset.tab;
  }
  const r = String(roleText).toLowerCase();
  if (r.includes("mining")) return "mining";
  if (r.includes("salvage")) return "salvage";
  if (r.includes("turret")) return "turret";
  if (r.includes("foot")) return "onfoot";
  if (r.includes("flight") || r.includes("pilot")) return "flight";
  return null;
}

function applyAutoRoleTransition(roleText) {
  const matchedPreset = resolvePresetForRole(roleText);
  const targetTab = matchedPreset && VALID_TABS.includes(matchedPreset.tab)
    ? matchedPreset.tab
    : resolveTabForRole(roleText);
  let changed = false;
  if (matchedPreset && state.activePresetId !== matchedPreset.id) {
    state.activePresetId = matchedPreset.id;
    state.draftLayoutsByTab = {};
    changed = true;
  }
  if (targetTab && targetTab !== state.activeTab) {
    state.activeTab = targetTab;
    changed = true;
  }
  return changed;
}

function syncAuthDrawerUx(badgeText) {
  const isAuthFailed = badgeText === "AUTH REQUIRED";
  if (els.passphraseAuthError) {
    els.passphraseAuthError.classList.toggle("hidden", !isAuthFailed);
  }

  if (!isDesktop || isPopout) {
    state.lastHandledBadge = badgeText;
    return;
  }

  const prevBadge = state.lastHandledBadge;

  if (isAuthFailed) {
    if (prevBadge !== "AUTH REQUIRED") {
      if (!isDrawerOpen()) {
        setDrawerOpen(true);
      }
      state.autoCollapseOnLivePending = true;
    }
  } else if (badgeText === "LIVE") {
    if (state.autoCollapseOnLivePending) {
      if (isDrawerOpen()) {
        setDrawerOpen(false);
      }
      state.autoCollapseOnLivePending = false;
    }
  }

  state.lastHandledBadge = badgeText;
}

function mutateCurrentTabLayout(sourceWidgetId, action) {
  const tab = state.activeTab;
  const container = getViewElement(tab);
  const current = captureTabLayout(container, tab, state.draftLayoutsByTab[tab]);
  if (!current || current.length === 0) return;

  const idx = current.findIndex((item) => item.widgetId === sourceWidgetId);
  if (idx < 0) return;

  if (action.type === "size") {
    current[idx] = { ...current[idx], size: action.size };
  } else if (action.type === "toggleVisible") {
    current[idx] = { ...current[idx], visible: !current[idx].visible };
  } else if (action.type === "move") {
    const nextIdx = idx + action.delta;
    if (nextIdx >= 0 && nextIdx < current.length) {
      const [moved] = current.splice(idx, 1);
      current.splice(nextIdx, 0, moved);
    }
  } else if (action.type === "swap") {
    const targetIdx = current.findIndex((item) => item.widgetId === action.targetId);
    if (targetIdx >= 0 && targetIdx !== idx) {
      const [moved] = current.splice(idx, 1);
      current.splice(targetIdx, 0, moved);
    }
  }

  state.draftLayoutsByTab[tab] = current.map((item, order) => ({ ...item, order }));
  renderActiveView(false);
}

const presetHandlers = {
  onFeedback: setFeedback,

  async onPasteClipboardText() {
    if (isDesktop) {
      try {
        const res = await sendBridgeCommand("pasteClipboardText");
        return res.text || "";
      } catch (err) {
        setFeedback(err.message);
        return "";
      }
    }
    try {
      return await navigator.clipboard.readText();
    } catch {
      return "";
    }
  },

  async onSelectPreset(presetId) {
    if (!presetId) return;
    state.activePresetId = presetId;
    state.draftLayoutsByTab = {};
    const preset = resolveActivePreset(state);
    if (preset && VALID_TABS.includes(preset.tab)) {
      state.activeTab = preset.tab;
    }
    if (isDesktop) {
      try {
        await sendBridgeCommand("setActivePreset", { presetId });
        setFeedback(`Activated preset '${preset?.name || presetId}'.`);
      } catch (err) {
        setFeedback(`Preset selection failed: ${err.message}`);
      }
    }
    renderAll(true);
  },

  async onSaveUserPreset(customName) {
    if (!isDesktop) return;
    const tab = state.activeTab;
    const container = getViewElement(tab);
    const widgets = captureTabLayout(container, tab, state.draftLayoutsByTab[tab]);
    const active = resolveActivePreset(state);
    const cleanName = customName && customName.trim()
      ? customName.trim()
      : (active && !active.isSuggested ? active.name : `Custom ${tab.toUpperCase()}`);
    const id = active && !active.isSuggested
      ? active.id
      : `user-${tab}-${Date.now()}`;

    const preset = {
      id,
      name: cleanName,
      roleKey: active?.roleKey || cleanName,
      tab,
      widgets,
      isSuggested: false,
      sourceSuggestedId: active?.sourceSuggestedId || (active?.isSuggested ? active.id : null)
    };

    try {
      const res = await sendBridgeCommand("saveUserPreset", { preset, activate: true });
      state.userPresets = Array.isArray(res.userPresets) ? res.userPresets : state.userPresets;
      state.activePresetId = res.activePresetId || res.preset?.id || id;
      state.draftLayoutsByTab = {};
      setFeedback(`Saved custom preset '${cleanName}'.`);
      renderAll(true);
    } catch (err) {
      setFeedback(`Save preset failed: ${err.message}`);
    }
  },

  async onDeleteUserPreset() {
    if (!isDesktop) return;
    const active = resolveActivePreset(state);
    if (!active || active.isSuggested) return;
    try {
      const res = await sendBridgeCommand("deleteUserPreset", { id: active.id });
      state.userPresets = Array.isArray(res.userPresets) ? res.userPresets : state.userPresets;
      state.activePresetId = res.activePresetId || null;
      state.draftLayoutsByTab = {};
      setFeedback(`Deleted custom preset '${active.name}'.`);
      renderAll(true);
    } catch (err) {
      setFeedback(`Delete preset failed: ${err.message}`);
    }
  },

  async onResetToSuggested() {
    if (!isDesktop) return;
    const active = resolveActivePreset(state);
    const suggestedId = active?.sourceSuggestedId || (active?.isSuggested ? active.id : null);
    if (!suggestedId) return;
    try {
      const res = await sendBridgeCommand("resetToSuggestedPreset", { id: suggestedId });
      state.userPresets = Array.isArray(res.userPresets) ? res.userPresets : state.userPresets;
      state.activePresetId = suggestedId;
      state.draftLayoutsByTab = {};
      await sendBridgeCommand("setActivePreset", { presetId: suggestedId });
      setFeedback(`Reset layout to Suggested preset '${suggestedId}'.`);
      renderAll(true);
    } catch (err) {
      setFeedback(`Reset preset failed: ${err.message}`);
    }
  },

  async onExportPresetJson() {
    if (!isDesktop) return null;
    const active = resolveActivePreset(state);
    if (!active) {
      setFeedback("No active preset selected to export.");
      return null;
    }
    try {
      const res = await sendBridgeCommand("exportPresetJson", { id: active.id });
      return res.json || "";
    } catch (err) {
      setFeedback(`Export failed: ${err.message}`);
      return null;
    }
  },

  async onImportPresetJson(jsonText) {
    if (!isDesktop) return "Desktop bridge required.";
    try {
      const res = await sendBridgeCommand("importPresetJson", { json: jsonText, activate: true });
      state.userPresets = Array.isArray(res.userPresets) ? res.userPresets : state.userPresets;
      state.activePresetId = res.activePresetId || res.preset?.id || state.activePresetId;
      state.draftLayoutsByTab = {};
      const imported = res.preset;
      if (imported && VALID_TABS.includes(imported.tab)) {
        state.activeTab = imported.tab;
      }
      setFeedback(`Imported custom preset '${imported?.name || "custom"}'.`);
      renderAll(true);
      return null;
    } catch (err) {
      return err.message;
    }
  }
};

function renderTopBar() {
  const badgeText = normalizeBadge(state.connectionState);
  els.badge.textContent = badgeText;
  els.badge.className = "badge " + (
    badgeText === "LIVE" ? "badge-live" :
    badgeText === "CONNECTING" ? "badge-connecting" :
    badgeText === "AUTH REQUIRED" ? "badge-auth" :
    "badge-disconnected"
  );

  if (els.roleBadge) {
    els.roleBadge.textContent = `ROLE: ${state.detectedRole || "N/A"}`;
  }

  if (els.btnEditLayout) {
    els.btnEditLayout.textContent = state.editLayoutMode ? "Done Editing" : "Edit Layout";
    els.btnEditLayout.setAttribute("aria-pressed", String(state.editLayoutMode));
    els.btnEditLayout.classList.toggle("btn-primary", state.editLayoutMode);
  }

  if (els.presetBar) {
    const showPresetBar = state.editLayoutMode && !isPopout;
    els.presetBar.classList.toggle("hidden", !showPresetBar);
    if (showPresetBar) {
      renderPresetToolbar(els.presetBar, state, presetHandlers);
    }
  }

  syncAuthDrawerUx(badgeText);

  if (isDesktop) {
    els.modeLabel.textContent = isPopout ? "POP-OUT VIEW" : "DESKTOP MONITOR 2";
    document.querySelectorAll(".desktop-only").forEach((el) => el.classList.remove("hidden"));
    document.querySelectorAll(".lan-only").forEach((el) => el.classList.add("hidden"));

    els.passphraseStatus.textContent = state.hasPassphrase ? "Configured (DPAPI)" : "Not Configured";
    els.toggleLan.checked = Boolean(state.lanEnabled);

    if (els.pairingPin) {
      els.pairingPin.textContent = state.pairingPin || "------";
    }
    if (els.pairedCount) {
      els.pairedCount.textContent = String(state.pairedClientCount ?? 0);
    }

    if (els.streamDeckPanel) {
      renderStreamDeckPanel(els.streamDeckPanel, state, { onFeedback: setFeedback });
    }

    if (els.btnAutoRole) {
      els.btnAutoRole.textContent = `Auto-Role: ${state.autoRoleSwitchEnabled ? "ON" : "OFF"}`;
      els.btnAutoRole.setAttribute("aria-pressed", String(Boolean(state.autoRoleSwitchEnabled)));
      els.btnAutoRole.classList.toggle("btn-primary", Boolean(state.autoRoleSwitchEnabled));
    }

    if (els.serverWarning) {
      if (state.serverWarning) {
        els.serverWarning.textContent = state.serverWarning;
        els.serverWarning.classList.remove("hidden");
      } else {
        els.serverWarning.classList.add("hidden");
      }
    }

    if (state.lanEnabled && state.lanUrl) {
      if (els.lanUrl.textContent !== state.lanUrl) {
        els.lanUrl.textContent = state.lanUrl;
        els.lanQr.innerHTML = state.lanQrSvg || "";
      }
      els.lanInfo.classList.remove("hidden");
    } else {
      if (els.lanUrl.textContent !== "N/A") {
        els.lanUrl.textContent = "N/A";
        els.lanQr.innerHTML = "";
      }
      els.lanInfo.classList.add("hidden");
    }
  } else {
    const isPaired = Boolean(state.lanToken);
    els.modeLabel.textContent = isPaired
      ? (isPopout ? "LAN POP-OUT (PAIRED)" : "LAN PAIRED (ACTION READY)")
      : (isPopout ? "LAN POP-OUT" : "LAN READ-ONLY");
    if (els.btnLanUnlock) els.btnLanUnlock.classList.toggle("hidden", isPaired);
    if (els.btnLanLock) els.btnLanLock.classList.toggle("hidden", !isPaired);
  }
}

function updateTabButtons() {
  const tabs = [
    ["onfoot", els.tabOnFoot, els.viewOnFoot],
    ["flight", els.tabFlight, els.viewFlight],
    ["turret", els.tabTurret, els.viewTurret],
    ["mining", els.tabMining, els.viewMining],
    ["salvage", els.tabSalvage, els.viewSalvage]
  ];
  for (const [name, btn, panel] of tabs) {
    const active = state.activeTab === name;
    if (btn) {
      btn.classList.toggle("active", active);
      btn.setAttribute("aria-selected", String(active));
    }
    if (panel) {
      panel.classList.toggle("hidden", !active);
    }
  }
}

function renderActiveView(forceSlow = false) {
  updateTabButtons();

  const layoutOptions = {
    preset: resolveActivePreset(state),
    draftWidgets: state.draftLayoutsByTab[state.activeTab] || null,
    editMode: state.editLayoutMode && !isPopout,
    onMutate: mutateCurrentTabLayout
  };

  const deps = {
    isDesktop,
    canTriggerActions: isDesktop || Boolean(state.lanToken),
    actions: state.actions,
    actionsStatus: state.actionsStatus,
    catalogMap: state.catalogMap,
    detectedRole: state.detectedRole,
    autoRoleSwitchEnabled: state.autoRoleSwitchEnabled,
    patcher: tieredPatcher,
    forceSlow,
    layoutOptions,
    onTriggerAction: handleTriggerAction,
    onRefreshActions: handleRefreshActions,
    onToggleAutoRoleSwitch: handleToggleAutoRoleSwitch
  };

  if (state.activeTab === "flight") {
    renderFlightView(els.viewFlight, state.frame, deps);
  } else if (state.activeTab === "turret") {
    renderTurretView(els.viewTurret, state.frame, deps);
  } else if (state.activeTab === "mining") {
    renderMiningView(els.viewMining, state.frame, deps);
  } else if (state.activeTab === "salvage") {
    renderSalvageView(els.viewSalvage, state.frame, deps);
  } else {
    renderOnFootView(els.viewOnFoot, state.frame, deps);
  }
}

function renderAll(forceSlow = false) {
  renderTopBar();
  renderActiveView(forceSlow);
}

function switchTab(tabName) {
  state.activeTab = VALID_TABS.includes(tabName) ? tabName : "flight";
  renderActiveView(true);
}

function handleUiPagePush(msg) {
  if (msg.presetId) {
    state.activePresetId = msg.presetId;
    state.draftLayoutsByTab = {};
    const matched = resolveActivePreset(state);
    if (!msg.tab && matched && VALID_TABS.includes(matched.tab)) {
      state.activeTab = matched.tab;
    }
  }
  if (msg.tab && VALID_TABS.includes(String(msg.tab).toLowerCase())) {
    state.activeTab = String(msg.tab).toLowerCase();
  }
  renderAll(true);
}

async function handleToggleAutoRoleSwitch() {
  if (!isDesktop) return;
  const next = !state.autoRoleSwitchEnabled;
  try {
    const res = await sendBridgeCommand("setAutoRoleSwitch", { enabled: next });
    state.autoRoleSwitchEnabled = Boolean(res.autoRoleSwitchEnabled);
    setFeedback(`Auto-Role Switch: ${state.autoRoleSwitchEnabled ? "ON" : "OFF"}`);
    if (state.autoRoleSwitchEnabled) {
      applyAutoRoleTransition(state.detectedRole);
    }
    renderAll(true);
  } catch (err) {
    setFeedback(`Auto-Role update failed: ${err.message}`);
  }
}

async function handleTriggerAction(actionName, holdable, holdMs = null) {
  if (isDesktop) {
    try {
      const res = await sendBridgeCommand("triggerAction", {
        actionId: actionName,
        holdMs: holdable ? Math.max(1, Math.min(10000, Number(holdMs) || 1)) : null
      });
      const suffix = res.message ? ` (${res.message})` : "";
      setFeedback(`Action '${res.actionName}': ${res.status}${suffix}`);
    } catch (err) {
      setFeedback(`Action failed: ${err.message}`);
    }
    return;
  }

  if (!state.lanToken) {
    openLanPinModal();
    return;
  }

  try {
    const bodyPayload = holdable
      ? { holdMs: Math.max(1, Math.min(10000, Number(holdMs) || 1)) }
      : {};
    const resp = await fetch(`/api/actions/${encodeURIComponent(actionName)}/trigger`, {
      method: "POST",
      headers: {
        "Content-Type": "application/json",
        Authorization: `Bearer ${state.lanToken}`
      },
      body: JSON.stringify(bodyPayload)
    });

    if (resp.status === 401) {
      state.lanToken = null;
      persistLanToken(null);
      setFeedback("LAN session expired or revoked — unlock with 6-digit PIN to use cockpit buttons.");
      renderAll(false);
      return;
    }

    const data = await resp.json().catch(() => null);
    if (data && typeof data === "object") {
      const suffix = data.message ? ` (${data.message})` : (data.error ? ` (${data.error})` : "");
      setFeedback(`Action '${data.actionName || actionName}': ${data.status || resp.status}${suffix}`);
    } else if (!resp.ok) {
      setFeedback(`Action '${actionName}' failed (HTTP ${resp.status}).`);
    }
  } catch {
    setFeedback(`Action '${actionName}' failed: network unreachable.`);
  }
}

async function handleRefreshActions() {
  if (isDesktop) {
    try {
      const res = await sendBridgeCommand("refreshActions");
      state.actions = Array.isArray(res.actions) ? res.actions : [];
      state.actionsStatus = res.error
        ? `Refresh failed (${res.error})`
        : `Discovered ${state.actions.length} triggerable actions.`;
      setFeedback(state.actionsStatus);
      renderAll(true);
    } catch (err) {
      state.actionsStatus = `Refresh actions failed: ${err.message}`;
      setFeedback(state.actionsStatus);
      renderAll(true);
    }
    return;
  }

  await fetchHttpActionsCatalog();
  renderAll(true);
}

async function fetchHttpActionsCatalog() {
  try {
    const resp = await fetch("/api/actions");
    if (!resp.ok) return;
    const data = await resp.json();
    if (Array.isArray(data.actions)) {
      state.actions = data.actions;
    }
    if (data.refreshError) {
      state.actionsStatus = `Refresh failed (${data.refreshError})`;
    }
    if (Array.isArray(data.fields)) {
      state.catalogMap = normalizeCatalog(data.fields);
    }
  } catch {
    // Ignore if offline.
  }
}

async function fetchHttpPresetsCatalog() {
  try {
    const resp = await fetch("/api/presets");
    if (!resp.ok) return;
    const data = await resp.json();
    if (Array.isArray(data.suggestedPresets)) {
      state.suggestedPresets = data.suggestedPresets;
    }
    if (Array.isArray(data.userPresets)) {
      state.userPresets = data.userPresets;
    }
    if (!state.activePresetId && data.activePresetId) {
      state.activePresetId = data.activePresetId;
    }
  } catch {
    // Ignore if offline.
  }
}

function openLanPinModal() {
  if (!els.lanPinModal) return;
  if (els.lanPinError) {
    els.lanPinError.textContent = "";
    els.lanPinError.classList.add("hidden");
  }
  if (els.lanPinInput) {
    els.lanPinInput.value = "";
  }
  els.lanPinModal.classList.remove("hidden");
  els.lanPinInput?.focus();
}

function closeLanPinModal() {
  if (!els.lanPinModal) return;
  els.lanPinModal.classList.add("hidden");
}

async function submitLanPin() {
  const pin = (els.lanPinInput?.value || "").trim();
  if (!/^\d{6}$/.test(pin)) {
    if (els.lanPinError) {
      els.lanPinError.textContent = "Enter the 6-digit numeric PIN displayed on Desktop Monitor 2.";
      els.lanPinError.classList.remove("hidden");
    }
    return;
  }

  try {
    const resp = await fetch("/api/pair", {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({ pin })
    });

    const data = await resp.json().catch(() => ({}));
    if (!resp.ok || !data.token) {
      if (els.lanPinError) {
        els.lanPinError.textContent = data.error || "Invalid pairing PIN.";
        els.lanPinError.classList.remove("hidden");
      }
      return;
    }

    state.lanToken = data.token;
    persistLanToken(data.token);
    closeLanPinModal();
    await fetchHttpActionsCatalog();
    renderAll(true);
  } catch (err) {
    if (els.lanPinError) {
      els.lanPinError.textContent = `Pairing failed: ${err.message}`;
      els.lanPinError.classList.remove("hidden");
    }
  }
}

function setupDesktopBridge() {
  if (!isDesktop) return;

  window.chrome.webview.addEventListener("message", (event) => {
    const msg = event.data;
    if (!msg || typeof msg !== "object") return;
    if (msg.type === "uiPage") {
      handleUiPagePush(msg);
      return;
    }
    if (msg.type === "actionsUpdated") {
      state.actions = Array.isArray(msg.actions) ? msg.actions : [];
      state.actionsStatus = msg.actionsRefreshError
        ? `Refresh failed (${msg.actionsRefreshError})`
        : `Discovered ${state.actions.length} triggerable actions.`;
      renderAll(false);
      return;
    }
    if (msg.type === "pairingChanged") {
      state.pairedClientCount = msg.pairedClientCount ?? state.pairedClientCount;
      renderTopBar();
      return;
    }
    if (!msg.id) return;
    const pending = pendingRequests.get(String(msg.id));
    if (!pending) return;
    pendingRequests.delete(String(msg.id));
    if (msg.ok) {
      pending.resolve(msg.data || {});
    } else {
      pending.reject(new Error(msg.error?.message || "Bridge command failed."));
    }
  });

  els.drawerToggle.addEventListener("click", () => {
    setDrawerOpen(!isDrawerOpen());
  });

  els.btnAutoRole?.addEventListener("click", handleToggleAutoRoleSwitch);

  els.btnSave.addEventListener("click", async () => {
    const value = els.passphraseInput.value;
    if (!value || !value.trim()) {
      setFeedback("Enter a passphrase before saving.");
      return;
    }
    try {
      state.autoCollapseOnLivePending = true;
      const res = await sendBridgeCommand("savePassphrase", { passphrase: value });
      els.passphraseInput.value = "";
      state.hasPassphrase = Boolean(res.hasPassphrase);
      state.connectionState = res.connectionState || state.connectionState;
      setFeedback("Passphrase saved (DPAPI encrypted).");
      renderTopBar();
    } catch (err) {
      setFeedback(err.message);
    }
  });

  els.btnPaste.addEventListener("click", async () => {
    try {
      state.autoCollapseOnLivePending = true;
      const res = await sendBridgeCommand("pastePassphraseFromClipboard");
      els.passphraseInput.value = "";
      state.hasPassphrase = Boolean(res.hasPassphrase);
      state.connectionState = res.connectionState || state.connectionState;
      setFeedback("Passphrase pasted from clipboard and saved.");
      renderTopBar();
    } catch (err) {
      setFeedback(err.message);
    }
  });

  els.btnClear.addEventListener("click", async () => {
    try {
      const res = await sendBridgeCommand("clearPassphrase");
      els.passphraseInput.value = "";
      state.hasPassphrase = Boolean(res.hasPassphrase);
      state.connectionState = res.connectionState || state.connectionState;
      setFeedback("Stored passphrase cleared.");
      renderTopBar();
    } catch (err) {
      setFeedback(err.message);
    }
  });

  els.btnSnapshot.addEventListener("click", async () => {
    try {
      const res = await sendBridgeCommand("exportSnapshot");
      setFeedback(`Snapshot exported: ${res.filePath}`);
    } catch (err) {
      setFeedback(`Snapshot export failed: ${err.message}`);
    }
  });

  els.toggleLan.addEventListener("change", async () => {
    try {
      const res = await sendBridgeCommand("setLanEnabled", { enabled: els.toggleLan.checked });
      state.lanEnabled = Boolean(res.lanEnabled);
      state.lanPort = res.lanPort || state.lanPort;
      state.localUrl = res.localUrl || state.localUrl;
      state.lanUrl = res.lanUrl || null;
      state.lanQrSvg = res.lanQrSvg || null;
      state.serverWarning = res.serverWarning || null;
      renderTopBar();
    } catch (err) {
      els.toggleLan.checked = state.lanEnabled;
      setFeedback(err.message);
    }
  });

  els.btnRotatePin?.addEventListener("click", async () => {
    try {
      const res = await sendBridgeCommand("rotatePairingPin");
      state.pairingPin = res.pairingPin || null;
      state.pairedClientCount = res.pairedClientCount ?? 0;
      setFeedback("Generated new 6-digit LAN pairing PIN.");
      renderTopBar();
    } catch (err) {
      setFeedback(`Rotate PIN failed: ${err.message}`);
    }
  });

  els.btnRevokeDevices?.addEventListener("click", async () => {
    try {
      const res = await sendBridgeCommand("revokePairedDevices");
      state.pairingPin = res.pairingPin || state.pairingPin;
      state.pairedClientCount = res.pairedClientCount ?? 0;
      setFeedback("Revoked all paired LAN devices.");
      renderTopBar();
    } catch (err) {
      setFeedback(`Revoke failed: ${err.message}`);
    }
  });

  sendBridgeCommand("getBootstrap")
    .then((data) => {
      state.hasPassphrase = Boolean(data.hasPassphrase);
      state.connectionState = data.connectionState || state.connectionState;
      state.actions = Array.isArray(data.actions) ? data.actions : [];
      state.actionsStatus = data.actionsRefreshError ? `Refresh failed (${data.actionsRefreshError})` : null;
      if (Array.isArray(data.fieldCatalog)) {
        state.catalogMap = normalizeCatalog(data.fieldCatalog);
      }
      state.suggestedPresets = Array.isArray(data.suggestedPresets) ? data.suggestedPresets : [];
      state.userPresets = Array.isArray(data.userPresets) ? data.userPresets : [];
      if (data.activePresetId !== undefined) {
        state.activePresetId = data.activePresetId;
      }
      state.detectedRole = data.detectedRole || state.detectedRole;
      state.autoRoleSwitchEnabled = Boolean(data.autoRoleSwitchEnabled);
      state.pairingPin = data.pairingPin || null;
      state.pairedClientCount = data.pairedClientCount ?? 0;
      state.lanEnabled = Boolean(data.lanEnabled);
      state.lanPort = data.lanPort || 8080;
      state.localUrl = data.localUrl || window.location.origin;
      state.lanUrl = data.lanUrl || null;
      state.lanQrSvg = data.lanQrSvg || null;
      state.serverWarning = data.serverWarning || null;
      renderAll(true);
    })
    .catch((err) => setFeedback(err.message));
}

function setupLanPairingUi() {
  if (isDesktop) return;

  els.btnLanUnlock?.addEventListener("click", openLanPinModal);
  els.btnLanLock?.addEventListener("click", () => {
    state.lanToken = null;
    persistLanToken(null);
    renderAll(false);
  });
  els.btnLanPinCancel?.addEventListener("click", closeLanPinModal);
  els.btnLanPinSubmit?.addEventListener("click", submitLanPin);
  els.lanPinInput?.addEventListener("keydown", (ev) => {
    if (ev.key === "Enter") {
      ev.preventDefault();
      submitLanPin();
    }
  });

  Promise.all([fetchHttpActionsCatalog(), fetchHttpPresetsCatalog()]).then(() => renderAll(true));
}

function applyServerState(payload) {
  if (!payload || typeof payload !== "object") return;
  const hadFrame = Boolean(state.frame);
  const prevRole = state.detectedRole;
  if (payload.connectionState) {
    state.connectionState = payload.connectionState;
  }
  state.statusDetail = payload.statusDetail || null;
  state.frame = payload.frame || null;
  if (payload.detectedRole !== undefined) {
    state.detectedRole = payload.detectedRole;
  }

  let switchedByRole = false;
  if (isDesktop && state.autoRoleSwitchEnabled && state.detectedRole && state.detectedRole !== prevRole && !isPopout) {
    switchedByRole = applyAutoRoleTransition(state.detectedRole);
  }

  renderAll((!hadFrame && Boolean(state.frame)) || switchedByRole);
}

function connectTelemetryStream() {
  fetch("/api/state")
    .then((r) => (r.ok ? r.json() : null))
    .then((data) => {
      if (data) applyServerState(data);
    })
    .catch(() => {});

  if (typeof EventSource !== "undefined") {
    const source = new EventSource("/api/stream");
    source.addEventListener("state", (event) => {
      try {
        applyServerState(JSON.parse(event.data));
      } catch {
        // Ignore malformed SSE frame.
      }
    });
  }
}

els.btnEditLayout?.addEventListener("click", () => {
  state.editLayoutMode = !state.editLayoutMode;
  if (state.editLayoutMode && !isDesktop) {
    fetchHttpPresetsCatalog().then(() => renderAll(false));
    return;
  }
  renderAll(false);
});

els.btnPopout?.addEventListener("click", () => {
  const baseUrl = String(state.localUrl || window.location.origin).replace(/\/+$/, "");
  const popoutUrl = `${baseUrl}/?tab=${encodeURIComponent(state.activeTab)}&popout=1`;
  window.open(popoutUrl, "_blank", "noopener");
  setFeedback(`Opened browser pop-out: ${popoutUrl}`);
});

els.tabFlight?.addEventListener("click", () => switchTab("flight"));
els.tabTurret?.addEventListener("click", () => switchTab("turret"));
els.tabMining?.addEventListener("click", () => switchTab("mining"));
els.tabSalvage?.addEventListener("click", () => switchTab("salvage"));
els.tabOnFoot?.addEventListener("click", () => switchTab("onfoot"));

setupDesktopBridge();
setupLanPairingUi();
connectTelemetryStream();
renderAll(true);
