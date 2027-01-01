import { renderFlightView } from "/views/flight.js";
import { renderOnFootView } from "/views/onfoot.js";

const isDesktop = Boolean(window.chrome && window.chrome.webview);

const state = {
  activeTab: "flight",
  connectionState: "DISCONNECTED",
  statusDetail: null,
  frame: null,
  hasPassphrase: false,
  actions: [],
  actionsStatus: null,
  lanEnabled: false,
  lanPort: 8080,
  lanUrl: null,
  lanQrSvg: null,
  serverWarning: null
};

let nextRequestId = 1;
const pendingRequests = new Map();

const els = {
  modeLabel: document.getElementById("mode-label"),
  tabFlight: document.getElementById("tab-flight"),
  tabOnFoot: document.getElementById("tab-onfoot"),
  viewFlight: document.getElementById("view-flight"),
  viewOnFoot: document.getElementById("view-onfoot"),
  badge: document.getElementById("connection-badge"),
  drawerToggle: document.getElementById("drawer-toggle"),
  drawer: document.getElementById("desktop-drawer"),
  passphraseInput: document.getElementById("passphrase-input"),
  passphraseStatus: document.getElementById("passphrase-status"),
  btnPaste: document.getElementById("btn-paste-passphrase"),
  btnSave: document.getElementById("btn-save-passphrase"),
  btnClear: document.getElementById("btn-clear-passphrase"),
  btnSnapshot: document.getElementById("btn-export-snapshot"),
  toggleLan: document.getElementById("toggle-lan"),
  serverWarning: document.getElementById("server-warning"),
  lanInfo: document.getElementById("lan-info"),
  lanQr: document.getElementById("lan-qr"),
  lanUrl: document.getElementById("lan-url"),
  feedback: document.getElementById("bridge-feedback")
};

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
  if (els.feedback) {
    els.feedback.textContent = text || "";
  }
}

function normalizeBadge(rawState) {
  const value = String(rawState || "DISCONNECTED").toUpperCase();
  if (value === "LIVE" || value === "CONNECTEDLIVE") return "LIVE";
  if (value === "CONNECTING") return "CONNECTING";
  if (value === "AUTH REQUIRED" || value === "AUTHFAILED") return "AUTH REQUIRED";
  return "DISCONNECTED";
}

function renderTopBar() {
  const badgeText = normalizeBadge(state.connectionState);
  els.badge.textContent = badgeText;
  els.badge.className = "badge " + (
    badgeText === "LIVE" ? "badge-live" :
    badgeText === "CONNECTING" ? "badge-connecting" :
    badgeText === "AUTH REQUIRED" ? "badge-auth" :
    "badge-disconnected"
  );

  if (isDesktop) {
    els.modeLabel.textContent = "DESKTOP MONITOR 2";
    document.querySelectorAll(".desktop-only").forEach((el) => el.classList.remove("hidden"));
    els.passphraseStatus.textContent = state.hasPassphrase ? "Configured (DPAPI)" : "Not Configured";
    els.toggleLan.checked = Boolean(state.lanEnabled);

    if (state.serverWarning) {
      els.serverWarning.textContent = state.serverWarning;
      els.serverWarning.classList.remove("hidden");
    } else {
      els.serverWarning.classList.add("hidden");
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
    els.modeLabel.textContent = "LAN READ-ONLY";
  }
}

function renderActiveView() {
  const deps = {
    isDesktop,
    actions: state.actions,
    actionsStatus: state.actionsStatus,
    onTriggerAction: handleTriggerAction,
    onRefreshActions: handleRefreshActions
  };

  if (state.activeTab === "flight") {
    els.viewFlight.classList.remove("hidden");
    els.viewOnFoot.classList.add("hidden");
    renderFlightView(els.viewFlight, state.frame, deps);
  } else {
    els.viewFlight.classList.add("hidden");
    els.viewOnFoot.classList.remove("hidden");
    renderOnFootView(els.viewOnFoot, state.frame, deps);
  }
}

function renderAll() {
  renderTopBar();
  renderActiveView();
}

function switchTab(tabName) {
  state.activeTab = tabName === "onfoot" ? "onfoot" : "flight";
  els.tabFlight.classList.toggle("active", state.activeTab === "flight");
  els.tabOnFoot.classList.toggle("active", state.activeTab === "onfoot");
  els.tabFlight.setAttribute("aria-selected", String(state.activeTab === "flight"));
  els.tabOnFoot.setAttribute("aria-selected", String(state.activeTab === "onfoot"));
  renderActiveView();
}

async function handleTriggerAction(actionName, holdable) {
  if (!isDesktop) return;
  try {
    const res = await sendBridgeCommand("triggerAction", {
      actionId: actionName,
      holdMs: holdable ? 0 : null
    });
    const suffix = res.message ? ` (${res.message})` : "";
    setFeedback(`Action '${res.actionName}': ${res.status}${suffix}`);
  } catch (err) {
    setFeedback(`Action failed: ${err.message}`);
  }
}

async function handleRefreshActions() {
  if (!isDesktop) return;
  try {
    const res = await sendBridgeCommand("refreshActions");
    state.actions = Array.isArray(res.actions) ? res.actions : [];
    state.actionsStatus = res.error
      ? `Refresh failed (${res.error})`
      : `Discovered ${state.actions.length} triggerable actions.`;
    setFeedback(state.actionsStatus);
    renderActiveView();
  } catch (err) {
    state.actionsStatus = `Refresh actions failed: ${err.message}`;
    setFeedback(state.actionsStatus);
    renderActiveView();
  }
}

function setupDesktopBridge() {
  if (!isDesktop) return;

  window.chrome.webview.addEventListener("message", (event) => {
    const msg = event.data;
    if (!msg || typeof msg !== "object" || !msg.id) return;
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
    const isHidden = els.drawer.classList.toggle("hidden");
    els.drawerToggle.setAttribute("aria-expanded", String(!isHidden));
  });

  els.btnSave.addEventListener("click", async () => {
    const value = els.passphraseInput.value;
    if (!value || !value.trim()) {
      setFeedback("Enter a passphrase before saving.");
      return;
    }
    try {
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
      state.lanUrl = res.lanUrl || null;
      state.lanQrSvg = res.lanQrSvg || null;
      state.serverWarning = res.serverWarning || null;
      renderTopBar();
    } catch (err) {
      els.toggleLan.checked = state.lanEnabled;
      setFeedback(err.message);
    }
  });

  sendBridgeCommand("getBootstrap")
    .then((data) => {
      state.hasPassphrase = Boolean(data.hasPassphrase);
      state.connectionState = data.connectionState || state.connectionState;
      state.actions = Array.isArray(data.actions) ? data.actions : [];
      state.lanEnabled = Boolean(data.lanEnabled);
      state.lanPort = data.lanPort || 8080;
      state.lanUrl = data.lanUrl || null;
      state.lanQrSvg = data.lanQrSvg || null;
      state.serverWarning = data.serverWarning || null;
      renderAll();
    })
    .catch((err) => setFeedback(err.message));
}

function applyServerState(payload) {
  if (!payload || typeof payload !== "object") return;
  if (payload.connectionState) {
    state.connectionState = payload.connectionState;
  }
  state.statusDetail = payload.statusDetail || null;
  state.frame = payload.frame || null;
  renderAll();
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

els.tabFlight.addEventListener("click", () => switchTab("flight"));
els.tabOnFoot.addEventListener("click", () => switchTab("onfoot"));

setupDesktopBridge();
connectTelemetryStream();
renderAll();
