import {
  createAnnunciatorPill,
  createBarGauge,
  createNumberCard,
  createShieldArcsWidget,
  createStatusBadge,
  patchShieldArcs,
  patchWeaponList,
  renderActionDeck,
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

function buildFlightSkeleton(cardsHost) {
  const shipCard = buildCard("Ship & Survivability (FLT-04)", [
    createShieldArcsWidget(),
    createNumberCard({ id: "veh_name", label: "Ship", cadence: "slow" }),
    createNumberCard({ id: "veh_class", label: "Class", cadence: "slow" }),
    createNumberCard({ id: "veh_manufacturer", label: "Manufacturer", cadence: "slow" }),
    createNumberCard({ id: "veh_type", label: "Type", cadence: "slow" }),
    createStatusBadge({ id: "master_mode", label: "Master Mode", cadence: "fast" }),
    createBarGauge({ id: "hull", label: "Hull Health", cadence: "fast" }),
    createStatusBadge({ id: "doors_open", label: "Doors", cadence: "fast" }),
    createStatusBadge({ id: "doors_lock", label: "Door Locks", cadence: "fast" }),
    createNumberCard({ id: "_gap_sig", label: "EM / IR / CS Signatures", kind: "placeholder", placeholderText: "N/A (Not in SDK)", cadence: "slow" })
  ], "widget-stack", "flight-shields-hull", "L");

  const kinematicsCard = buildCard("Kinematics & Fuel", [
    createNumberCard({ id: "speed", label: "Speed", cadence: "fast" }),
    createNumberCard({ id: "alt", label: "Altitude (ASL)", cadence: "fast" }),
    createNumberCard({ id: "radar_alt", label: "Radar Altitude", cadence: "fast" }),
    createNumberCard({ id: "vsi", label: "Vertical Speed", cadence: "fast" }),
    createNumberCard({ id: "heading", label: "Heading", cadence: "fast" }),
    createNumberCard({ id: "g_current", label: "G-Load", cadence: "fast" }),
    createBarGauge({ id: "boost_reserves", label: "Boost Reserves", cadence: "fast" }),
    createBarGauge({ id: "h2_fuel", label: "Hydrogen Fuel", cadence: "fast" }),
    createBarGauge({ id: "qt_fuel", label: "Quantum Fuel", cadence: "fast" })
  ], "widget-stack", "flight-attitude-bar", "L");

  const systemsCard = buildCard("Flight Systems & Quantum", [
    createStatusBadge({ id: "gear", label: "Gear", cadence: "fast" }),
    createStatusBadge({ id: "vtol", label: "VTOL", cadence: "fast" }),
    createStatusBadge({ id: "lights", label: "Lights", cadence: "fast" }),
    createStatusBadge({ id: "is_landed", label: "Landed", cadence: "fast" }),
    createStatusBadge({ id: "ifcs_coupled", label: "Decoupled", cadence: "fast" }),
    createStatusBadge({ id: "ifcs_cruise", label: "Cruise", cadence: "fast" }),
    createStatusBadge({ id: "ifcs_speed_limiter", label: "Speed Limiter", cadence: "fast" }),
    createStatusBadge({ id: "ifcs_g_safe", label: "G-Safe", cadence: "fast" }),
    createStatusBadge({ id: "qt_state", label: "QT State", cadence: "fast" }),
    createNumberCard({ id: "qt_dest", label: "QT Destination", cadence: "fast" }),
    createNumberCard({ id: "qt_eta", label: "QT ETA", cadence: "fast" })
  ], "widget-stack", "flight-ifcs-toggles", "M");

  const powerDoorsCard = document.createElement("div");
  powerDoorsCard.className = "card";
  powerDoorsCard.dataset.widgetId = "flight-power-doors";
  powerDoorsCard.dataset.defaultSize = "M";
  powerDoorsCard.innerHTML = `<h2 class="card-title">Power &amp; Doors (FLT-04)</h2>`;
  const powerStack = document.createElement("div");
  powerStack.className = "widget-stack";
  powerStack.append(
    createStatusBadge({ id: "pwr_all", label: "All Power", cadence: "fast" }),
    createStatusBadge({ id: "pwr_plants", label: "Powerplants", cadence: "fast" }),
    createStatusBadge({ id: "pwr_engines", label: "Engines", cadence: "fast" }),
    createStatusBadge({ id: "pwr_weapons", label: "Weapons", cadence: "fast" }),
    createStatusBadge({ id: "pwr_shields", label: "Shields", cadence: "fast" }),
    createStatusBadge({ id: "pwr_coolers", label: "Coolers", cadence: "fast" }),
    createStatusBadge({ id: "pwr_life_support", label: "Life Support", cadence: "fast" })
  );
  const powerControls = document.createElement("div");
  powerControls.className = "actions-grid power-controls-strip";
  powerDoorsCard.append(powerStack, powerControls);

  const weaponsCard = document.createElement("div");
  weaponsCard.className = "card";
  weaponsCard.dataset.widgetId = "flight-weapons-cm";
  weaponsCard.dataset.defaultSize = "L";
  weaponsCard.innerHTML = `<h2 class="card-title">Weapons &amp; Countermeasures (FLT-05)</h2>`;
  const cmCounters = document.createElement("div");
  cmCounters.className = "cm-counter-grid";
  cmCounters.append(
    createNumberCard({ id: "wpn_decoys", label: "DECOY", cadence: "fast" }),
    createNumberCard({ id: "wpn_noise", label: "NOISE", cadence: "fast" })
  );
  const weaponsStack = document.createElement("div");
  weaponsStack.className = "widget-stack";
  weaponsStack.append(
    createStatusBadge({ id: "wpn_preset_name", label: "Active Preset", cadence: "fast" }),
    createNumberCard({ id: "wpn_ready_count", label: "Weapons Ready", cadence: "fast" }),
    createStatusBadge({ id: "wpn_gimbal", label: "Gimbals", cadence: "fast" }),
    createStatusBadge({ id: "wpn_stagger", label: "Staggered Fire", cadence: "fast" }),
    createStatusBadge({ id: "wpn_lag_pip", label: "Lead / Lag Pip", cadence: "fast" }),
    createStatusBadge({ id: "wpn_single_pip", label: "Single Pip", cadence: "fast" }),
    createStatusBadge({ id: "wpn_prec_lines", label: "Precision Lines", cadence: "fast" }),
    createStatusBadge({ id: "wpn_pip_fade", label: "Pip Fade", cadence: "fast" }),
    createStatusBadge({ id: "wpn_magnified", label: "Magnify UI", cadence: "fast" }),
    createNumberCard({ id: "_gap_ammo", label: "Weapon Ammo / Heat %", kind: "placeholder", placeholderText: "N/A (Not in SDK)", cadence: "slow" })
  );
  const weaponList = document.createElement("div");
  weaponList.className = "weapons-list";
  const weaponControls = document.createElement("div");
  weaponControls.className = "actions-grid weapon-controls-strip";
  weaponsCard.append(cmCounters, weaponsStack, weaponList, weaponControls);

  const annRow = buildCard("Cockpit Annunciators (FLT-07)", [
    createAnnunciatorPill({ id: "ann_pwr", shortLabel: "PWR", cadence: "fast" }),
    createAnnunciatorPill({ id: "ann_wpn", shortLabel: "WPN", cadence: "fast" }),
    createAnnunciatorPill({ id: "ann_thr", shortLabel: "THR", cadence: "fast" }),
    createAnnunciatorPill({ id: "ann_shld", shortLabel: "SHLD", cadence: "fast" }),
    createAnnunciatorPill({ id: "ann_cool", shortLabel: "COOL", cadence: "fast" }),
    createAnnunciatorPill({ id: "ann_qdrv", shortLabel: "QDRV", cadence: "fast" }),
    createAnnunciatorPill({ id: "ann_radr", shortLabel: "RADR", cadence: "fast" }),
    createAnnunciatorPill({ id: "ann_prox", shortLabel: "PROX", cadence: "fast" }),
    createAnnunciatorPill({ id: "ann_hit", shortLabel: "HIT", cadence: "fast" }),
    createAnnunciatorPill({ id: "ann_misl", shortLabel: "MISL", cadence: "fast" })
  ], "annunciator-grid", "flight-annunciators", "L");

  cardsHost.append(shipCard, kinematicsCard, systemsCard, powerDoorsCard, weaponsCard, annRow);
}

export function renderFlightView(container, frame, deps) {
  let cardsHost = container.querySelector(".telemetry-cards");
  let actionsHost = container.querySelector(".actions-host");

  if (!cardsHost) {
    container.innerHTML = `<div class="grid telemetry-cards"></div><div class="grid actions-host" style="margin-top:12px;"></div>`;
    cardsHost = container.querySelector(".telemetry-cards");
    actionsHost = container.querySelector(".actions-host");
    buildFlightSkeleton(cardsHost);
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

  renderActionDeck(actionsHost, { ...deps, actionWidgetId: "flight-actions" });

  if (deps.layoutOptions) {
    applySnapGridLayout(container, "flight", deps.layoutOptions);
  }
}
