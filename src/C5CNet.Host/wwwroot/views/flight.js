function fmt(val, suffix = "", digits = 1) {
  if (val === null || val === undefined || val === "") {
    return { text: "N/A", cls: "na" };
  }
  if (typeof val === "number") {
    return { text: `${Number.isInteger(val) ? val : val.toFixed(digits)}${suffix}`, cls: "" };
  }
  return { text: `${val}${suffix}`, cls: "" };
}

function fmtBool(val, trueLabel = "ON", falseLabel = "OFF") {
  if (val === null || val === undefined) return { text: "N/A", cls: "na" };
  return { text: val ? trueLabel : falseLabel, cls: "" };
}

function fmtAvail(avail) {
  if (!avail) return { text: "N/A", cls: "na" };
  return { text: `${avail.active ? "ACTIVE" : "STANDBY"} (${avail.enabled ? "EN" : "DIS"})`, cls: "" };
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

export function renderFlightView(container, frame, deps) {
  const f = frame?.flight || null;
  const p = f?.power || null;

  const hullCard = `
    <div class="card">
      <h2 class="card-title">Ship &amp; Survivability</h2>
      <div class="kv-list">
        ${row("Ship", fmt(f?.shipName))}
        ${row("Class", fmt(f?.className))}
        ${row("Manufacturer", fmt(f?.manufacturer))}
        ${row("Type", fmt(f?.vehicleType))}
        ${row("Master Mode", fmt(f?.masterMode))}
        ${row("Hull Health", fmt(f?.hullHealth !== null && f?.hullHealth !== undefined ? f.hullHealth * 100 : null, "%", 0))}
        ${row("Shield Level", fmt(f?.shieldLevel !== null && f?.shieldLevel !== undefined ? f.shieldLevel * 100 : null, "%", 0))}
      </div>
    </div>`;

  const flightCard = `
    <div class="card">
      <h2 class="card-title">Kinematics &amp; Fuel</h2>
      <div class="kv-list">
        ${row("Speed", fmt(f?.speedMps, " m/s", 0))}
        ${row("Altitude (ASL)", fmt(f?.altitudeM, " m", 0))}
        ${row("Radar Altitude", fmt(f?.radarAltitudeM, " m", 0))}
        ${row("Vertical Speed", fmt(f?.verticalSpeedMps, " m/s", 1))}
        ${row("Heading", fmt(f?.headingDeg, "°", 0))}
        ${row("G-Load", fmt(f?.gMeter?.current, " G", 2))}
        ${row("Hydrogen Fuel", fmt(f?.hydrogenFuel !== null && f?.hydrogenFuel !== undefined ? f.hydrogenFuel * 100 : null, "%", 0))}
        ${row("Quantum Fuel", fmt(f?.quantumFuel !== null && f?.quantumFuel !== undefined ? f.quantumFuel * 100 : null, "%", 0))}
      </div>
    </div>`;

  const systemsCard = `
    <div class="card">
      <h2 class="card-title">Flight Systems &amp; Quantum</h2>
      <div class="kv-list">
        ${row("Gear", fmt(f?.gearState))}
        ${row("VTOL", fmt(f?.vtolState))}
        ${row("Lights", fmtBool(f?.lightsEnabled))}
        ${row("Landed", fmtBool(f?.isLanded, "YES", "NO"))}
        ${row("Coupled", fmtAvail(f?.coupled))}
        ${row("Cruise", fmtAvail(f?.cruiseMode))}
        ${row("Speed Limiter", fmtAvail(f?.speedLimiter))}
        ${row("QT State", fmt(f?.quantumState))}
        ${row("QT Destination", fmt(f?.quantumDestination))}
        ${row("QT ETA", fmt(f?.quantumEtaSeconds, " s", 0))}
      </div>
    </div>`;

  const powerAndGapsCard = `
    <div class="card">
      <h2 class="card-title">Power &amp; Alpha 5.0 Unexposed Slots</h2>
      <div class="kv-list">
        ${row("Powerplants", fmtBool(p?.powerplants))}
        ${row("Engines", fmtBool(p?.engines))}
        ${row("Weapons", fmtBool(p?.weapons))}
        ${row("Shields", fmtBool(p?.shieldGenerators))}
        ${placeholderRow("Pitch / Roll Attitude")}
        ${placeholderRow("Weapon Ammo / Heat")}
        ${placeholderRow("Cargo SCU Manifest")}
        ${placeholderRow("Component Wear %")}
        ${placeholderRow("Exact World (X, Y, Z)")}
      </div>
    </div>`;

  let cardsHost = container.querySelector(".telemetry-cards");
  let actionsHost = container.querySelector(".actions-host");

  if (!cardsHost) {
    container.innerHTML = `<div class="grid telemetry-cards"></div><div class="grid actions-host" style="margin-top:12px;"></div>`;
    cardsHost = container.querySelector(".telemetry-cards");
    actionsHost = container.querySelector(".actions-host");
  }

  cardsHost.innerHTML = `${hullCard}${flightCard}${systemsCard}${powerAndGapsCard}`;

  if (deps.isDesktop) {
    const actionsKey = JSON.stringify([deps.actionsStatus || "", deps.actions.map((a) => [a.actionName, a.holdable])]);
    if (actionsHost.dataset.actionsKey !== actionsKey) {
      actionsHost.dataset.actionsKey = actionsKey;
      const emptyHint = deps.actionsStatus
        ? escapeHtml(deps.actionsStatus)
        : "No live actions cached. Connect to Star Citizen and click Refresh Actions.";
      const buttonsHtml = deps.actions.length > 0
        ? deps.actions.map((a) =>
            `<button class="action-btn" type="button" data-action="${escapeHtml(a.actionName)}" data-holdable="${a.holdable ? "1" : "0"}">${escapeHtml(a.actionName)}</button>`
          ).join("")
        : `<span class="hint">${emptyHint}</span>`;

      actionsHost.innerHTML = `
        <div class="card">
          <h2 class="card-title">Desktop Actions (Dynamic §4 List)</h2>
          <div class="action-row">
            <button id="btn-refresh-actions-flight" class="btn btn-secondary" type="button">Refresh Actions</button>
          </div>
          <div class="actions-grid">${buttonsHtml}</div>
        </div>`;

      actionsHost.querySelector("#btn-refresh-actions-flight")?.addEventListener("click", deps.onRefreshActions);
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
