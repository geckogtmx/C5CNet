import {
  createAnnunciatorPill,
  createBarGauge,
  createNumberCard,
  createShieldArcsWidget,
  createStatusBadge,
  patchShieldArcs,
  renderActionDeck,
  renderDynamicControlStrip
} from "/widgets.js";
import { applySnapGridLayout, buildCard } from "/views/layout-editor.js";

const SALVAGE_CONTROLS = [
  { actionName: "v_lights", label: "Exterior Lights" },
  { actionName: "v_power_toggle", label: "All Power" },
  { actionName: "v_power_toggle_shields", label: "Shields" },
  { actionName: "v_toggle_all_doors", label: "Open / Close Doors" },
  { actionName: "v_toggle_all_doorlocks", label: "Lock / Unlock Doors" }
];

function buildSalvageSkeleton(cardsHost) {
  const statusCard = document.createElement("div");
  statusCard.className = "card";
  statusCard.dataset.widgetId = "salvage-status";
  statusCard.dataset.defaultSize = "L";
  statusCard.innerHTML = `<h2 class="card-title">Salvage Station &amp; Ship Controls</h2>`;
  const statusStack = document.createElement("div");
  statusStack.className = "widget-stack";
  statusStack.append(
    createNumberCard({ id: "veh_name", label: "Ship", cadence: "slow" }),
    createNumberCard({ id: "veh_class", label: "Class", cadence: "slow" }),
    createStatusBadge({ id: "operator_mode", label: "Operator Mode", cadence: "slow" }),
    createNumberCard({ id: "crew_role", label: "Seat / Role", cadence: "slow" }),
    createStatusBadge({ id: "lights", label: "Exterior Lights", cadence: "fast" }),
    createStatusBadge({ id: "doors_open", label: "Doors", cadence: "fast" }),
    createStatusBadge({ id: "doors_lock", label: "Door Locks", cadence: "fast" }),
    createNumberCard({ id: "_gap_salvage_beam", label: "Salvage Beam Mode / Yield", kind: "placeholder", placeholderText: "N/A (Not in SDK)", cadence: "slow" }),
    createNumberCard({ id: "_gap_salvage_buffer", label: "Filler Station / Buffer SCU", kind: "placeholder", placeholderText: "N/A (Not in SDK)", cadence: "slow" })
  );
  const controls = document.createElement("div");
  controls.className = "actions-grid salvage-controls-strip";
  statusCard.append(statusStack, controls);

  const flightCard = buildCard("Hover, Attitude & Fuel", [
    createNumberCard({ id: "speed", label: "Speed", cadence: "fast" }),
    createNumberCard({ id: "alt", label: "Altitude (ASL)", cadence: "fast" }),
    createNumberCard({ id: "radar_alt", label: "Radar Altitude", cadence: "fast" }),
    createNumberCard({ id: "vsi", label: "Vertical Speed", cadence: "fast" }),
    createNumberCard({ id: "heading", label: "Heading", cadence: "fast" }),
    createBarGauge({ id: "boost_reserves", label: "Boost Reserves", cadence: "fast" }),
    createBarGauge({ id: "h2_fuel", label: "Hydrogen Fuel", cadence: "fast" }),
    createBarGauge({ id: "qt_fuel", label: "Quantum Fuel", cadence: "fast" }),
    createStatusBadge({ id: "gear", label: "Landing Gear", cadence: "fast" }),
    createStatusBadge({ id: "vtol", label: "VTOL", cadence: "fast" }),
    createStatusBadge({ id: "is_landed", label: "Landed", cadence: "fast" })
  ], "widget-stack", "salvage-flight-fuel", "M");

  const shieldsPowerCard = document.createElement("div");
  shieldsPowerCard.className = "card";
  shieldsPowerCard.dataset.widgetId = "salvage-shields-power";
  shieldsPowerCard.dataset.defaultSize = "M";
  shieldsPowerCard.innerHTML = `<h2 class="card-title">Shields, Power &amp; Warnings</h2>`;
  const spStack = document.createElement("div");
  spStack.className = "widget-stack";
  spStack.append(
    createShieldArcsWidget(),
    createBarGauge({ id: "hull", label: "Hull Integrity", cadence: "fast" }),
    createStatusBadge({ id: "pwr_all", label: "All Power", cadence: "fast" }),
    createStatusBadge({ id: "pwr_engines", label: "Engines", cadence: "fast" }),
    createStatusBadge({ id: "pwr_shields", label: "Shields", cadence: "fast" }),
    createStatusBadge({ id: "pwr_coolers", label: "Coolers", cadence: "fast" })
  );
  const annGrid = document.createElement("div");
  annGrid.className = "annunciator-grid";
  annGrid.style.marginTop = "10px";
  annGrid.append(
    createAnnunciatorPill({ id: "ann_pwr", shortLabel: "PWR", cadence: "fast" }),
    createAnnunciatorPill({ id: "ann_thr", shortLabel: "THR", cadence: "fast" }),
    createAnnunciatorPill({ id: "ann_shld", shortLabel: "SHLD", cadence: "fast" }),
    createAnnunciatorPill({ id: "ann_cool", shortLabel: "COOL", cadence: "fast" }),
    createAnnunciatorPill({ id: "ann_prox", shortLabel: "PROX", cadence: "fast" }),
    createAnnunciatorPill({ id: "ann_hit", shortLabel: "HIT", cadence: "fast" }),
    createAnnunciatorPill({ id: "ann_misl", shortLabel: "MISL", cadence: "fast" })
  );
  shieldsPowerCard.append(spStack, annGrid);

  cardsHost.append(statusCard, flightCard, shieldsPowerCard);
}

export function renderSalvageView(container, frame, deps) {
  let cardsHost = container.querySelector(".telemetry-cards");
  let actionsHost = container.querySelector(".actions-host");

  if (!cardsHost) {
    container.innerHTML = `<div class="grid telemetry-cards"></div><div class="grid actions-host" style="margin-top:12px;"></div>`;
    cardsHost = container.querySelector(".telemetry-cards");
    actionsHost = container.querySelector(".actions-host");
    buildSalvageSkeleton(cardsHost);
    container.dataset.needsInitialPatch = "1";
  }

  const forceSlow = Boolean(deps.forceSlow || container.dataset.needsInitialPatch === "1");
  delete container.dataset.needsInitialPatch;

  if (deps.patcher) {
    deps.patcher.patch(cardsHost, frame, deps.catalogMap, { forceSlow });
  }
  patchShieldArcs(cardsHost.querySelector(".shield-arcs-box"), frame);
  renderDynamicControlStrip(cardsHost.querySelector(".salvage-controls-strip"), SALVAGE_CONTROLS, deps);
  renderActionDeck(actionsHost, { ...deps, actionWidgetId: "salvage-actions" });

  if (deps.layoutOptions) {
    applySnapGridLayout(container, "salvage", deps.layoutOptions);
  }
}
