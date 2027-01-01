import {
  createAnnunciatorPill,
  createBarGauge,
  createNumberCard,
  createShieldArcsWidget,
  createStatusBadge,
  patchShieldArcs,
  renderActionDeck
} from "/widgets.js";
import { applySnapGridLayout, buildCard } from "/views/layout-editor.js";

function buildFlightSkeleton(cardsHost) {
  const shipCard = buildCard("Ship & Survivability (FLT-04)", [
    createShieldArcsWidget(),
    createNumberCard({ id: "ship_name", label: "Ship", cadence: "slow" }),
    createNumberCard({ id: "class_name", label: "Class", cadence: "slow" }),
    createStatusBadge({ id: "master_mode", label: "Master Mode", cadence: "fast" }),
    createBarGauge({ id: "hull_health", label: "Hull Health", cadence: "fast" }),
    createStatusBadge({ id: "doors_open", label: "Doors", cadence: "fast" }),
    createStatusBadge({ id: "doors_lock", label: "Door Locks", cadence: "fast" })
  ], "widget-stack", "flight-shields-hull", "M");

  const kinematicsCard = buildCard("Kinematics & Fuel", [
    createNumberCard({ id: "speed", label: "Speed", cadence: "fast" }),
    createNumberCard({ id: "altitude", label: "Altitude (ASL)", cadence: "fast" }),
    createNumberCard({ id: "radar_alt", label: "Radar Altitude", cadence: "fast" }),
    createNumberCard({ id: "v_speed", label: "Vertical Speed", cadence: "fast" }),
    createNumberCard({ id: "heading", label: "Heading", cadence: "fast" }),
    createNumberCard({ id: "g_meter", label: "G-Load", cadence: "fast" }),
    createBarGauge({ id: "boost_reserves", label: "Boost Reserves", cadence: "fast" }),
    createBarGauge({ id: "hydrogen_fuel", label: "Hydrogen Fuel", cadence: "fast" }),
    createBarGauge({ id: "quantum_fuel", label: "Quantum Fuel", cadence: "fast" })
  ], "widget-stack", "flight-attitude-bar", "L");

  const systemsCard = buildCard("Flight Systems & Quantum", [
    createStatusBadge({ id: "gear", label: "Gear", cadence: "fast" }),
    createStatusBadge({ id: "vtol", label: "VTOL", cadence: "fast" }),
    createStatusBadge({ id: "lights", label: "Lights", cadence: "fast" }),
    createStatusBadge({ id: "landed", label: "Landed", cadence: "fast" }),
    createStatusBadge({ id: "coupled", label: "Coupled", cadence: "fast" }),
    createStatusBadge({ id: "cruise", label: "Cruise", cadence: "fast" }),
    createStatusBadge({ id: "speed_limiter", label: "Speed Limiter", cadence: "fast" }),
    createStatusBadge({ id: "gsafe", label: "G-Safe", cadence: "fast" }),
    createStatusBadge({ id: "qt_state", label: "QT State", cadence: "fast" }),
    createNumberCard({ id: "qt_dest", label: "QT Destination", cadence: "fast" }),
    createNumberCard({ id: "qt_eta", label: "QT ETA", cadence: "fast" })
  ], "widget-stack", "flight-ifcs-toggles", "M");

  const powerAndWeaponsCard = buildCard("Power, Weapons & Gaps (FLT-05)", [
    createStatusBadge({ id: "pwr_powerplants", label: "Powerplants", cadence: "fast" }),
    createStatusBadge({ id: "pwr_engines", label: "Engines", cadence: "fast" }),
    createStatusBadge({ id: "pwr_weapons", label: "Weapons", cadence: "fast" }),
    createStatusBadge({ id: "pwr_shields", label: "Shields", cadence: "fast" }),
    createStatusBadge({ id: "wpn_preset_name", label: "Weapon Preset", cadence: "fast" }),
    createNumberCard({ id: "wpn_ready_count", label: "Weapons Ready", cadence: "fast" }),
    createNumberCard({ id: "wpn_decoys", label: "Decoy Charges", cadence: "fast" }),
    createNumberCard({ id: "wpn_noise", label: "Noise Charges", cadence: "fast" }),
    createNumberCard({ id: "_gap_sig", label: "EM / IR / CS Signatures", kind: "placeholder", placeholderText: "N/A (Not in SDK)", cadence: "slow" }),
    createNumberCard({ id: "_gap_ammo", label: "Weapon Ammo / Heat", kind: "placeholder", placeholderText: "N/A (Not in SDK)", cadence: "slow" })
  ], "widget-stack", "flight-fuel-propulsion", "M");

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

  cardsHost.append(shipCard, kinematicsCard, systemsCard, powerAndWeaponsCard, annRow);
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

  renderActionDeck(actionsHost, { ...deps, actionWidgetId: "flight-actions" });

  if (deps.layoutOptions) {
    applySnapGridLayout(container, "flight", deps.layoutOptions);
  }
}
