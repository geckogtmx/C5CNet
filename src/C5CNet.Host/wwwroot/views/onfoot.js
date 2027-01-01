function fmt(val, suffix = "", digits = 1) {
  if (val === null || val === undefined || val === "") {
    return { text: "N/A", cls: "na" };
  }
  if (typeof val === "number") {
    return { text: `${Number.isInteger(val) ? val : val.toFixed(digits)}${suffix}`, cls: "" };
  }
  return { text: `${val}${suffix}`, cls: "" };
}

function fmtGauge(gauge, suffix = "") {
  if (!gauge) return { text: "N/A", cls: "na" };
  return { text: `${gauge.current.toFixed(1)} / ${gauge.max.toFixed(1)}${suffix}`, cls: "" };
}

function fmtBool(val, trueLabel = "YES", falseLabel = "NO") {
  if (val === null || val === undefined) return { text: "N/A", cls: "na" };
  return { text: val ? trueLabel : falseLabel, cls: "" };
}

function placeholderRow(label) {
  return `<span class="kv-key">${escapeHtml(label)}</span><span class="kv-val placeholder">PLACEHOLDER</span>`;
}

function row(label, formatted) {
  return `<span class="kv-key">${escapeHtml(label)}</span><span class="kv-val ${formatted.cls}">${escapeHtml(formatted.text)}</span>`;
}

function escapeHtml(text) {
  return String(text)
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;");
}

export function renderOnFootView(container, frame, deps) {
  const a = frame?.actor || null;
  const d = frame?.diagnostics || null;
  const locationText = a?.locationHierarchy && a.locationHierarchy.length > 0
    ? a.locationHierarchy.join(" / ")
    : null;

  const identityCard = `
    <div class="card">
      <h2 class="card-title">Actor &amp; Location</h2>
      <div class="kv-list">
        ${row("Player", fmt(a?.playerName))}
        ${row("Locomotion", fmt(a?.locomotion))}
        ${row("Operator Mode", fmt(a?.operatorMode))}
        ${row("Crew Role / Seat", fmt(a?.crewRole || a?.seatName))}
        ${row("aUEC Balance", fmt(a?.uecBalance, " aUEC", 0))}
        ${row("CrimeStat", fmt(a?.crimeStat, "", 0))}
        ${row("Location", fmt(locationText))}
        ${row("Jurisdiction", fmt(a?.jurisdiction))}
        ${row("Armistice Zone", fmtBool(a?.armisticeZone))}
      </div>
    </div>`;

  const vitalsCard = `
    <div class="card">
      <h2 class="card-title">Vitals &amp; Environment</h2>
      <div class="kv-list">
        ${row("Health", fmtGauge(a?.health))}
        ${row("Oxygen", fmtGauge(a?.oxygen))}
        ${row("Hunger", fmtGauge(a?.hunger))}
        ${row("Thirst", fmtGauge(a?.thirst))}
        ${row("Heart Rate", fmt(a?.heartRateBpm, " bpm", 0))}
        ${row("Body Temp", fmt(a?.bodyTemperatureC?.current, " °C", 1))}
        ${row("Gravity", fmt(a?.gravityG, " G", 2))}
        ${row("Atmosphere", fmtBool(a?.breathableAtmosphere, "BREATHABLE", "UNBREATHABLE"))}
        ${row("Ext Temp", fmt(a?.externalTemperatureC, " °C", 1))}
      </div>
    </div>`;

  const missionAndDiagCard = `
    <div class="card">
      <h2 class="card-title">Tracked Contract &amp; Diagnostics</h2>
      <div class="kv-list">
        ${row("Contract", fmt(a?.trackedContractTitle))}
        ${row("Objective", fmt(a?.trackedContractObjective))}
        ${row("Client FPS", fmt(d?.clientFps, " fps", 0))}
        ${row("Server FPS", fmt(d?.serverFps, " fps", 1))}
        ${row("Ping", fmt(d?.pingMs, " ms", 0))}
        ${row("VRAM Used", fmt(d?.vramUsedMb, " MB", 0))}
        ${row("Shard", fmt(d?.shardName))}
      </div>
    </div>`;

  const gapsCard = `
    <div class="card">
      <h2 class="card-title">Alpha 5.0 Unexposed Slots</h2>
      <div class="kv-list">
        ${placeholderRow("Inventory / Backpack")}
        ${placeholderRow("Weapon Magazine Ammo")}
        ${placeholderRow("Limb Medical Tiers")}
        ${placeholderRow("Party / Squad Positions")}
        ${placeholderRow("Reputation Ranks")}
      </div>
    </div>`;

  let cardsHost = container.querySelector(".telemetry-cards");
  let actionsHost = container.querySelector(".actions-host");

  if (!cardsHost) {
    container.innerHTML = `<div class="grid telemetry-cards"></div><div class="grid actions-host" style="margin-top:12px;"></div>`;
    cardsHost = container.querySelector(".telemetry-cards");
    actionsHost = container.querySelector(".actions-host");
  }

  cardsHost.innerHTML = `${identityCard}${vitalsCard}${missionAndDiagCard}${gapsCard}`;

  if (deps.isDesktop) {
    const actionsKey = JSON.stringify([deps.actionsStatus || "", deps.actions.map((act) => [act.actionName, act.holdable])]);
    if (actionsHost.dataset.actionsKey !== actionsKey) {
      actionsHost.dataset.actionsKey = actionsKey;
      const emptyHint = deps.actionsStatus
        ? escapeHtml(deps.actionsStatus)
        : "No live actions cached. Connect to Star Citizen and click Refresh Actions.";
      const buttonsHtml = deps.actions.length > 0
        ? deps.actions.map((act) =>
            `<button class="action-btn" type="button" data-action="${escapeHtml(act.actionName)}" data-holdable="${act.holdable ? "1" : "0"}">${escapeHtml(act.actionName)}</button>`
          ).join("")
        : `<span class="hint">${emptyHint}</span>`;

      actionsHost.innerHTML = `
        <div class="card">
          <h2 class="card-title">Desktop Actions (Dynamic §4 List)</h2>
          <div class="action-row">
            <button id="btn-refresh-actions-onfoot" class="btn btn-secondary" type="button">Refresh Actions</button>
          </div>
          <div class="actions-grid">${buttonsHtml}</div>
        </div>`;

      actionsHost.querySelector("#btn-refresh-actions-onfoot")?.addEventListener("click", deps.onRefreshActions);
      actionsHost.querySelectorAll(".action-btn").forEach((btn) => {
        btn.addEventListener("click", () => {
          deps.onTriggerAction(btn.dataset.action, btn.dataset.holdable === "1");
        });
      });
    }
  } else {
    actionsHost.innerHTML = "";
    delete actionsHost.dataset.actionsKey;
  }
}
