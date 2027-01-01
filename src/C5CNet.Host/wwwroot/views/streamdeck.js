function copyText(text, label, onFeedback) {
  if (!text) return;
  if (navigator.clipboard && typeof navigator.clipboard.writeText === "function") {
    navigator.clipboard.writeText(text)
      .then(() => onFeedback?.(`Copied ${label} to clipboard.`))
      .catch(() => onFeedback?.(`Copy ${label} manually from the box.`));
  } else {
    onFeedback?.(`Select and copy ${label} from the box.`);
  }
}

export function renderStreamDeckPanel(container, state, handlers) {
  if (!container) return;

  if (!container.dataset.initialized) {
    container.dataset.initialized = "1";
    container.innerHTML = `
      <h3>Stream Deck HTTP Builder (CTRL-03)</h3>
      <p class="hint">
        Static HTTP triggers for Stream Deck XL / Mini / Plus / Mobile (Website / API Ninja / Companion).
        C5CNet never switches Stream Deck profiles automatically (ADR-005).
      </p>

      <div class="sd-builder-section">
        <label class="sd-label" for="sd-action-select">Discovered Star Citizen Action:</label>
        <div class="input-row">
          <select id="sd-action-select" class="preset-select"></select>
          <button id="sd-copy-action-url" type="button" class="btn btn-secondary">Copy URL</button>
          <button id="sd-copy-action-body" type="button" class="btn btn-secondary">Copy Body</button>
        </div>
        <div class="sd-preview-box">
          <div><span class="sd-method">POST</span> <code id="sd-action-url" class="lan-url"></code></div>
          <div><span class="sd-method">BODY</span> <code id="sd-action-body" class="sd-code-inline">{}</code></div>
        </div>
      </div>

      <div class="sd-builder-section">
        <label class="sd-label" for="sd-field-select">Telemetry Field (Live Label Readout):</label>
        <div class="input-row">
          <select id="sd-field-select" class="preset-select"></select>
          <button id="sd-copy-field-url" type="button" class="btn btn-secondary">Copy Field URL</button>
        </div>
        <div class="sd-preview-box">
          <div><span class="sd-method">GET</span> <code id="sd-field-url" class="lan-url"></code></div>
        </div>
      </div>`;

    const actionSelect = container.querySelector("#sd-action-select");
    const fieldSelect = container.querySelector("#sd-field-select");

    actionSelect?.addEventListener("change", () => updatePreviews(container, state));
    fieldSelect?.addEventListener("change", () => updatePreviews(container, state));

    container.querySelector("#sd-copy-action-url")?.addEventListener("click", () => {
      copyText(container.querySelector("#sd-action-url")?.textContent, "Action POST URL", handlers?.onFeedback);
    });
    container.querySelector("#sd-copy-action-body")?.addEventListener("click", () => {
      copyText(container.querySelector("#sd-action-body")?.textContent, "Action JSON Body", handlers?.onFeedback);
    });
    container.querySelector("#sd-copy-field-url")?.addEventListener("click", () => {
      copyText(container.querySelector("#sd-field-url")?.textContent, "Field GET URL", handlers?.onFeedback);
    });
  }

  populateSelects(container, state);
  updatePreviews(container, state);
}

function populateSelects(container, state) {
  const actionSelect = container.querySelector("#sd-action-select");
  const actions = Array.isArray(state.actions) ? state.actions : [];
  const actionKey = JSON.stringify(actions.map((a) => [a.actionName, Boolean(a.holdable)]));
  if (actionSelect && actionSelect.dataset.optionsKey !== actionKey) {
    actionSelect.dataset.optionsKey = actionKey;
    const prev = actionSelect.value;
    actionSelect.innerHTML = "";
    if (actions.length === 0) {
      const opt = document.createElement("option");
      opt.value = "v_lights";
      opt.dataset.holdable = "0";
      opt.textContent = "(Connect SC & Refresh Actions — example: v_lights)";
      actionSelect.appendChild(opt);
    } else {
      for (const a of actions) {
        const opt = document.createElement("option");
        opt.value = a.actionName;
        opt.dataset.holdable = a.holdable ? "1" : "0";
        opt.textContent = `${a.actionName}${a.holdable ? " [holdable]" : ""}`;
        actionSelect.appendChild(opt);
      }
      if (prev && [...actionSelect.options].some((o) => o.value === prev)) {
        actionSelect.value = prev;
      }
    }
  }

  const fieldSelect = container.querySelector("#sd-field-select");
  const catalogEntries = state.catalogMap instanceof Map ? [...state.catalogMap.values()] : [];
  const fieldKey = JSON.stringify(catalogEntries.map((f) => f.id));
  if (fieldSelect && fieldSelect.dataset.optionsKey !== fieldKey) {
    fieldSelect.dataset.optionsKey = fieldKey;
    const prev = fieldSelect.value;
    fieldSelect.innerHTML = "";
    for (const f of catalogEntries) {
      const opt = document.createElement("option");
      opt.value = f.id;
      opt.textContent = `${f.id} — ${f.longLabel || f.label}`;
      fieldSelect.appendChild(opt);
    }
    if (prev && [...fieldSelect.options].some((o) => o.value === prev)) {
      fieldSelect.value = prev;
    }
  }
}

function updatePreviews(container, state) {
  const baseUrl = String(state.localUrl || window.location.origin).replace(/\/+$/, "");
  const actionSelect = container.querySelector("#sd-action-select");
  const fieldSelect = container.querySelector("#sd-field-select");

  const selectedActionOpt = actionSelect?.selectedOptions?.[0];
  const actionName = selectedActionOpt?.value || "v_lights";
  const holdable = selectedActionOpt?.dataset?.holdable === "1";

  const actionUrlEl = container.querySelector("#sd-action-url");
  const actionBodyEl = container.querySelector("#sd-action-body");
  if (actionUrlEl) {
    actionUrlEl.textContent = `${baseUrl}/api/actions/${encodeURIComponent(actionName)}/trigger`;
  }
  if (actionBodyEl) {
    actionBodyEl.textContent = holdable ? `{"holdMs":500}` : `{}`;
  }

  const fieldId = fieldSelect?.value || "speed";
  const fieldUrlEl = container.querySelector("#sd-field-url");
  if (fieldUrlEl) {
    fieldUrlEl.textContent = `${baseUrl}/api/field/${encodeURIComponent(fieldId)}`;
  }
}
