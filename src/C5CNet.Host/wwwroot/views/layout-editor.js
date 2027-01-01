const VALID_SIZES = ["S", "M", "L"];

export function buildCard(titleText, widgets, gridClass = "widget-stack", widgetId = null, defaultSize = "M") {
  const card = document.createElement("div");
  card.className = "card";
  if (widgetId) {
    card.dataset.widgetId = widgetId;
    card.dataset.widgetLabel = titleText;
    card.dataset.size = defaultSize;
  }

  const title = document.createElement("h2");
  title.className = "card-title";
  title.textContent = titleText;

  const list = document.createElement("div");
  list.className = gridClass;
  for (const w of widgets) {
    list.appendChild(w);
  }

  card.append(title, list);
  return card;
}

export function resolveActivePreset(state) {
  const userPresets = Array.isArray(state.userPresets) ? state.userPresets : [];
  const suggestedPresets = Array.isArray(state.suggestedPresets) ? state.suggestedPresets : [];
  const all = [...userPresets, ...suggestedPresets];
  if (state.activePresetId) {
    const match = all.find((p) => p.id.toLowerCase() === String(state.activePresetId).toLowerCase());
    if (match) return match;
  }
  return all.find((p) => (p.tab || "flight") === state.activeTab) || null;
}

export function captureTabLayout(container, tabName, existingDraft = null) {
  const cards = [...container.querySelectorAll(".telemetry-cards > .card[data-widget-id], .actions-host > .card[data-widget-id]")];
  if (cards.length === 0) return existingDraft || [];

  const items = cards.map((card, idx) => {
    const orderVal = Number(card.dataset.order);
    const sizeVal = VALID_SIZES.includes(card.dataset.size) ? card.dataset.size : "M";
    return {
      widgetId: card.dataset.widgetId,
      visible: card.dataset.widgetVisible !== "0",
      size: sizeVal,
      order: Number.isFinite(orderVal) ? orderVal : idx
    };
  });

  items.sort((a, b) => a.order - b.order);
  return items.map((item, idx) => ({ ...item, order: idx }));
}

function ensureEditToolbar(card, onMutate) {
  let bar = card.querySelector(":scope > .widget-edit-bar");
  if (!bar) {
    bar = document.createElement("div");
    bar.className = "widget-edit-bar";
    bar.innerHTML = `
      <span class="edit-drag-handle" title="Drag card to reorder">⋮⋮</span>
      <span class="edit-size-group">
        <button type="button" class="edit-btn edit-size-btn" data-size="S">S</button>
        <button type="button" class="edit-btn edit-size-btn" data-size="M">M</button>
        <button type="button" class="edit-btn edit-size-btn" data-size="L">L</button>
      </span>
      <span class="edit-move-group">
        <button type="button" class="edit-btn edit-move-up" title="Move earlier">◀</button>
        <button type="button" class="edit-btn edit-move-down" title="Move later">▶</button>
        <button type="button" class="edit-btn edit-vis-btn">Hide</button>
      </span>`;

    bar.querySelectorAll(".edit-size-btn").forEach((btn) => {
      btn.addEventListener("click", (ev) => {
        ev.stopPropagation();
        onMutate(card.dataset.widgetId, { type: "size", size: btn.dataset.size });
      });
    });

    bar.querySelector(".edit-move-up")?.addEventListener("click", (ev) => {
      ev.stopPropagation();
      onMutate(card.dataset.widgetId, { type: "move", delta: -1 });
    });

    bar.querySelector(".edit-move-down")?.addEventListener("click", (ev) => {
      ev.stopPropagation();
      onMutate(card.dataset.widgetId, { type: "move", delta: 1 });
    });

    bar.querySelector(".edit-vis-btn")?.addEventListener("click", (ev) => {
      ev.stopPropagation();
      onMutate(card.dataset.widgetId, { type: "toggleVisible" });
    });

    card.addEventListener("dragstart", (ev) => {
      if (!card.draggable) return;
      ev.dataTransfer?.setData("text/plain", card.dataset.widgetId || "");
      card.classList.add("dragging");
    });

    card.addEventListener("dragend", () => {
      card.classList.remove("dragging");
    });

    card.addEventListener("dragover", (ev) => {
      if (!card.draggable) return;
      ev.preventDefault();
      card.classList.add("drag-over");
    });

    card.addEventListener("dragleave", () => {
      card.classList.remove("drag-over");
    });

    card.addEventListener("drop", (ev) => {
      if (!card.draggable) return;
      ev.preventDefault();
      card.classList.remove("drag-over");
      const sourceId = ev.dataTransfer?.getData("text/plain");
      if (sourceId && sourceId !== card.dataset.widgetId) {
        onMutate(sourceId, { type: "swap", targetId: card.dataset.widgetId });
      }
    });

    card.prepend(bar);
  }
  return bar;
}

export function applySnapGridLayout(container, tabName, options) {
  if (!container) return;
  const { preset, draftWidgets, editMode, onMutate } = options || {};
  const cards = [...container.querySelectorAll(".telemetry-cards > .card[data-widget-id], .actions-host > .card[data-widget-id]")];
  if (cards.length === 0) return;

  const useDraft = Array.isArray(draftWidgets) && draftWidgets.length > 0;
  const presetMatchesTab = preset && (preset.tab || "flight") === tabName;
  const placementList = useDraft ? draftWidgets : (presetMatchesTab ? (preset.widgets || []) : []);
  const placementMap = new Map(placementList.map((w) => [w.widgetId, w]));

  cards.forEach((card, defaultIdx) => {
    const id = card.dataset.widgetId;
    const rule = placementMap.get(id);

    let visible = true;
    let size = card.dataset.defaultSize || (id === "flight-annunciators" ? "L" : "M");
    let order = 100 + defaultIdx;

    if (placementMap.size > 0) {
      if (rule) {
        visible = rule.visible !== false;
        size = VALID_SIZES.includes(rule.size) ? rule.size : size;
        order = Number.isFinite(rule.order) ? rule.order : defaultIdx;
      } else if (presetMatchesTab) {
        // Minimal or focused tab preset hides unlisted cards cleanly ("60% Rule")
        visible = false;
      }
    }

    card.dataset.size = size;
    card.dataset.order = String(order);
    card.dataset.widgetVisible = visible ? "1" : "0";
    card.style.order = String(order);

    card.classList.toggle("layout-card-hidden", !visible && !editMode);
    card.classList.toggle("layout-card-hidden-preview", !visible && Boolean(editMode));
    card.draggable = Boolean(editMode);

    if (editMode && onMutate) {
      const bar = ensureEditToolbar(card, onMutate);
      bar.classList.remove("hidden");
      bar.querySelectorAll(".edit-size-btn").forEach((btn) => {
        btn.classList.toggle("active", btn.dataset.size === size);
      });
      const visBtn = bar.querySelector(".edit-vis-btn");
      if (visBtn) {
        visBtn.textContent = visible ? "Hide" : "Show";
      }
    } else {
      const bar = card.querySelector(":scope > .widget-edit-bar");
      if (bar) bar.classList.add("hidden");
    }
  });
}

export function renderPresetToolbar(barEl, state, handlers) {
  if (!barEl) return;

  if (!barEl.dataset.initialized) {
    barEl.dataset.initialized = "1";
    barEl.innerHTML = `
      <div class="preset-bar-row">
        <label class="preset-select-label" for="preset-select">Layout Preset:</label>
        <select id="preset-select" class="preset-select"></select>
        <div class="preset-bar-actions desktop-only">
          <input id="preset-name-input" type="text" class="preset-name-input" maxlength="48" placeholder="Custom preset name..." />
          <button id="btn-paste-preset-name" type="button" class="btn btn-secondary">Paste Name</button>
          <button id="btn-save-preset" type="button" class="btn btn-primary">Save Custom</button>
          <button id="btn-delete-preset" type="button" class="btn btn-danger">Delete</button>
          <button id="btn-reset-preset" type="button" class="btn btn-secondary">Reset to Suggested</button>
          <button id="btn-export-preset" type="button" class="btn btn-secondary">Export JSON</button>
          <button id="btn-toggle-import" type="button" class="btn btn-secondary">Import JSON</button>
        </div>
      </div>
      <div id="preset-json-panel" class="preset-json-panel hidden">
        <div class="preset-json-head">
          <strong id="preset-json-title">Preset JSON</strong>
          <div class="action-row">
            <button id="btn-paste-preset-json" type="button" class="btn btn-secondary hidden">Paste JSON</button>
            <button id="btn-copy-preset-json" type="button" class="btn btn-secondary hidden">Copy JSON</button>
            <button id="btn-submit-import-json" type="button" class="btn btn-primary hidden">Import Preset</button>
            <button id="btn-close-preset-json" type="button" class="btn btn-secondary">Close</button>
          </div>
        </div>
        <textarea id="preset-json-textarea" class="preset-json-textarea" rows="5" placeholder="Paste C5CNet preset JSON here..."></textarea>
        <div id="preset-json-error" class="error-banner hidden" role="alert"></div>
      </div>`;

    const selectEl = barEl.querySelector("#preset-select");
    const nameInput = barEl.querySelector("#preset-name-input");
    const jsonPanel = barEl.querySelector("#preset-json-panel");
    const jsonTitle = barEl.querySelector("#preset-json-title");
    const jsonTextarea = barEl.querySelector("#preset-json-textarea");
    const jsonError = barEl.querySelector("#preset-json-error");
    const btnPasteJson = barEl.querySelector("#btn-paste-preset-json");
    const btnCopy = barEl.querySelector("#btn-copy-preset-json");
    const btnSubmitImport = barEl.querySelector("#btn-submit-import-json");

    selectEl?.addEventListener("change", () => {
      handlers.onSelectPreset?.(selectEl.value);
    });

    barEl.querySelector("#btn-paste-preset-name")?.addEventListener("click", async () => {
      const text = await handlers.onPasteClipboardText?.();
      if (text && nameInput) {
        nameInput.value = text.slice(0, 48);
      }
    });

    btnPasteJson?.addEventListener("click", async () => {
      const text = await handlers.onPasteClipboardText?.();
      if (text && jsonTextarea && !jsonTextarea.readOnly) {
        jsonTextarea.value = text;
      }
    });

    barEl.querySelector("#btn-save-preset")?.addEventListener("click", () => {
      handlers.onSaveUserPreset?.(nameInput?.value || "");
    });

    barEl.querySelector("#btn-delete-preset")?.addEventListener("click", () => {
      handlers.onDeleteUserPreset?.();
    });

    barEl.querySelector("#btn-reset-preset")?.addEventListener("click", () => {
      handlers.onResetToSuggested?.();
    });

    barEl.querySelector("#btn-export-preset")?.addEventListener("click", async () => {
      const json = await handlers.onExportPresetJson?.();
      if (!json) return;
      jsonTitle.textContent = "Exported Preset JSON";
      jsonTextarea.value = json;
      jsonTextarea.readOnly = true;
      btnCopy.classList.remove("hidden");
      btnPasteJson?.classList.add("hidden");
      btnSubmitImport.classList.add("hidden");
      jsonError.classList.add("hidden");
      jsonPanel.classList.remove("hidden");
    });

    barEl.querySelector("#btn-toggle-import")?.addEventListener("click", () => {
      jsonTitle.textContent = "Import Preset JSON";
      jsonTextarea.value = "";
      jsonTextarea.readOnly = false;
      btnCopy.classList.add("hidden");
      btnPasteJson?.classList.remove("hidden");
      btnSubmitImport.classList.remove("hidden");
      jsonError.classList.add("hidden");
      jsonPanel.classList.remove("hidden");
    });

    btnCopy?.addEventListener("click", async () => {
      try {
        await navigator.clipboard.writeText(jsonTextarea.value);
        handlers.onFeedback?.("Exported preset JSON copied to clipboard.");
      } catch {
        jsonTextarea.select();
        handlers.onFeedback?.("Select and copy the exported JSON above.");
      }
    });

    btnSubmitImport?.addEventListener("click", async () => {
      jsonError.classList.add("hidden");
      const err = await handlers.onImportPresetJson?.(jsonTextarea.value);
      if (err) {
        jsonError.textContent = err;
        jsonError.classList.remove("hidden");
      } else {
        jsonPanel.classList.add("hidden");
      }
    });

    barEl.querySelector("#btn-close-preset-json")?.addEventListener("click", () => {
      jsonPanel.classList.add("hidden");
    });
  }

  const selectEl = barEl.querySelector("#preset-select");
  const suggestedPresets = Array.isArray(state.suggestedPresets) ? state.suggestedPresets : [];
  const userPresets = Array.isArray(state.userPresets) ? state.userPresets : [];
  const active = resolveActivePreset(state);

  const optionsKey = JSON.stringify([
    suggestedPresets.map((p) => [p.id, p.name]),
    userPresets.map((p) => [p.id, p.name]),
    active?.id || ""
  ]);

  if (selectEl && selectEl.dataset.optionsKey !== optionsKey) {
    selectEl.dataset.optionsKey = optionsKey;
    selectEl.innerHTML = "";

    const userGroup = document.createElement("optgroup");
    userGroup.label = "User Preset Memories";
    if (userPresets.length === 0) {
      const emptyOpt = document.createElement("option");
      emptyOpt.disabled = true;
      emptyOpt.textContent = "(No custom presets saved yet)";
      userGroup.appendChild(emptyOpt);
    } else {
      for (const p of userPresets) {
        const opt = document.createElement("option");
        opt.value = p.id;
        opt.textContent = `${p.name} [${p.tab}]`;
        userGroup.appendChild(opt);
      }
    }

    const sugGroup = document.createElement("optgroup");
    sugGroup.label = "Suggested Presets (Read-Only)";
    for (const p of suggestedPresets) {
      const opt = document.createElement("option");
      opt.value = p.id;
      opt.textContent = `${p.name} [${p.tab}]`;
      sugGroup.appendChild(opt);
    }

    selectEl.append(userGroup, sugGroup);
    if (active) {
      selectEl.value = active.id;
    }
  }

  const delBtn = barEl.querySelector("#btn-delete-preset");
  const resetBtn = barEl.querySelector("#btn-reset-preset");
  const isUserPreset = Boolean(active && !active.isSuggested);
  const hasSuggestedSource = Boolean(active && (active.sourceSuggestedId || active.isSuggested));
  if (delBtn) delBtn.disabled = !isUserPreset;
  if (resetBtn) resetBtn.disabled = !hasSuggestedSource;

  barEl.querySelectorAll(".desktop-only").forEach((el) => {
    el.classList.toggle("hidden", !state.isDesktop);
  });
}
