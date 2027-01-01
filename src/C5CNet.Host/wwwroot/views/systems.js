import {
  createBarGauge,
  createNumberCard,
  createShieldArcsWidget,
  createStatusBadge,
  patchShieldArcs,
  patchWeaponList,
  renderDynamicControlStrip
} from "/widgets.js";
import { applySnapGridLayout, buildCard } from "/views/layout-editor.js";

const POWER_AND_DOOR_CONTROLS = [
  { actionName: "v_power_toggle", label: "All Power" },
  { actionName: "v_power_toggle_thrusters", label: "Engines" },
  { actionName: "v_power_toggle_weapons", label: "Weapons" },
  { actionName: "v_power_toggle_shields", label: "Shields" },
  { actionName: "v_toggle_all_doors", label: "Open / Close Doors" },
  { actionName: "v_toggle_all_doorlocks", label: "Lock / Unlock Doors" }
];

const WEAPON_CONTROLS = [
  { actionName: "v_weapon_gimbals_state_toggle", label: "Gimbals" },
  { actionName: "v_weapon_staggered_fire_toggle", label: "Staggered" },
  { actionName: "v_weapon_pip_toggle_lead_lag", label: "Lead / Lag" },
  { actionName: "v_weapon_pip_combination_type_toggle", label: "Single Pip" },
  { actionName: "v_weapon_pip_prec_line_toggle", label: "Prec Lines" },
  { actionName: "v_weapon_pip_fade_toggle", label: "Pip Fade" },
  { actionName: "v_weapon_ui_scale_toggle", label: "Magnify" }
];

function buildSystemsSkeleton(cardsHost) {
  // FLT-04: Shields, Hull Integrity & Fuel
  const integrityCard = document.createElement("div");
  integrityCard.className = "card";
  integrityCard.dataset.widgetId = "systems-shields-arcs";
  integrityCard.dataset.defaultSize = "L";
  integrityCard.innerHTML = `<h2 class="card-title">FLT-04 · Shields, Hull &amp; Fuel</h2>`;
  const shieldArcs = createShieldArcsWidget();
  const integrityStack = document.createElement("div");
  integrityStack.className = "widget-stack";
  integrityStack.append(
    shieldArcs,
    createBarGauge({ id: "hull_health", label: "Hull Integrity", cadence: "fast" }),
    createBarGauge({ id: "h2_fuel", label: "Hydrogen Fuel", cadence: "fast" }),
    createBarGauge({ id: "qt_fuel", label: "Quantum Fuel", cadence: "fast" }),
    createNumberCard({ id: "_gap_sig_em_ir_cs", label: "EM / IR / CS Signatures", kind: "placeholder", placeholderText: "N/A (Not in SDK)", cadence: "slow" })
  );
  integrityCard.appendChild(integrityStack);

  // FLT-04: Power Subsystems & Doors + Toggles
  const powerDoorsCard = document.createElement("div");
  powerDoorsCard.className = "card";
  powerDoorsCard.dataset.widgetId = "systems-power-distributor";
  powerDoorsCard.dataset.defaultSize = "M";
  powerDoorsCard.innerHTML = `<h2 class="card-title">FLT-04 · Power &amp; Doors</h2>`;
  const powerStack = document.createElement("div");
  powerStack.className = "widget-stack";
  powerStack.append(
    createStatusBadge({ id: "pwr_all", label: "All Power", cadence: "fast" }),
    createStatusBadge({ id: "pwr_engines", label: "Engines", cadence: "fast" }),
    createStatusBadge({ id: "pwr_weapons", label: "Weapons", cadence: "fast" }),
    createStatusBadge({ id: "pwr_shields", label: "Shields", cadence: "fast" }),
    createStatusBadge({ id: "pwr_coolers", label: "Coolers", cadence: "fast" }),
    createStatusBadge({ id: "pwr_life_support", label: "Life Support", cadence: "fast" }),
    createStatusBadge({ id: "doors_open", label: "Doors Open", cadence: "fast" }),
    createStatusBadge({ id: "doors_lock", label: "Door Locks", cadence: "fast" })
  );
  const powerControls = document.createElement("div");
  powerControls.className = "actions-grid power-controls-strip";
  powerDoorsCard.append(powerStack, powerControls);

  // FLT-05: Weapons & Countermeasures
  const weaponsCard = document.createElement("div");
  weaponsCard.className = "card";
  weaponsCard.dataset.widgetId = "systems-weapons-list";
  weaponsCard.dataset.defaultSize = "L";
  weaponsCard.innerHTML = `<h2 class="card-title">FLT-05 · Weapons &amp; Countermeasures</h2>`;
  const cmCounters = document.createElement("div");
  cmCounters.className = "cm-counter-grid";
  cmCounters.append(
    createNumberCard({ id: "wpn_decoys", label: "DECOY", cadence: "fast" }),
    createNumberCard({ id: "wpn_noise", label: "NOISE", cadence: "fast" })
  );
  const weaponsHeaderStack = document.createElement("div");
  weaponsHeaderStack.className = "widget-stack";
  weaponsHeaderStack.append(
    createStatusBadge({ id: "wpn_preset_name", label: "Active Preset", cadence: "fast" }),
    createStatusBadge({ id: "wpn_gimbal", label: "Gimbals", cadence: "fast" }),
    createStatusBadge({ id: "wpn_stagger", label: "Staggered Fire", cadence: "fast" }),
    createStatusBadge({ id: "wpn_lag_pip", label: "Lead / Lag Pip", cadence: "fast" }),
    createStatusBadge({ id: "wpn_single_pip", label: "Single Pip", cadence: "fast" }),
    createStatusBadge({ id: "wpn_prec_lines", label: "Precision Lines", cadence: "fast" }),
    createStatusBadge({ id: "wpn_pip_fade", label: "Pip Fade", cadence: "fast" }),
    createStatusBadge({ id: "wpn_magnified", label: "Magnify UI", cadence: "fast" }),
    createNumberCard({ id: "_gap_wpn_ammo_heat", label: "Ammo / Weapon Heat %", kind: "placeholder", placeholderText: "N/A (Not in SDK)", cadence: "slow" })
  );
  const weaponList = document.createElement("div");
  weaponList.className = "weapons-list";
  const weaponControls = document.createElement("div");
  weaponControls.className = "actions-grid weapon-controls-strip";
  weaponsCard.append(cmCounters, weaponsHeaderStack, weaponList, weaponControls);

  const shipSummaryCard = buildCard("Vehicle Identity", [
    createNumberCard({ id: "veh_name", label: "Ship", cadence: "slow" }),
    createNumberCard({ id: "veh_class", label: "Class", cadence: "slow" }),
    createNumberCard({ id: "veh_manufacturer", label: "Manufacturer", cadence: "slow" }),
    createNumberCard({ id: "veh_type", label: "Type", cadence: "slow" })
  ], "widget-stack", "systems-doors-locks", "M");

  cardsHost.append(integrityCard, powerDoorsCard, weaponsCard, shipSummaryCard);
}

export function renderSystemsView(container, frame, deps) {
  let cardsHost = container.querySelector(".telemetry-cards");
  if (!cardsHost) {
    container.innerHTML = `<div class="grid telemetry-cards"></div>`;
    cardsHost = container.querySelector(".telemetry-cards");
    buildSystemsSkeleton(cardsHost);
    container.dataset.needsInitialPatch = "1";
  }

  const forceSlow = Boolean(deps.forceSlow || container.dataset.needsInitialPatch === "1");
  delete container.dataset.needsInitialPatch;

  if (deps.patcher) {
    deps.patcher.patch(cardsHost, frame, deps.catalogMap, { forceSlow });
  }
  patchShieldArcs(cardsHost.querySelector(".shield-arcs-box"), frame);
  patchWeaponList(cardsHost.querySelector(".weapons-list"), frame);
  renderDynamicControlStrip(cardsHost.querySelector(".power-controls-strip"), POWER_AND_DOOR_CONTROLS, deps);
  renderDynamicControlStrip(cardsHost.querySelector(".weapon-controls-strip"), WEAPON_CONTROLS, deps);

  if (deps.layoutOptions) {
    applySnapGridLayout(container, "systems", deps.layoutOptions);
  }
}
