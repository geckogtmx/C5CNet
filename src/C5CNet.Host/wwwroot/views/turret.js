import {
  createAnnunciatorPill,
  createBarGauge,
  createNumberCard,
  createStatusBadge,
  patchWeaponList,
  renderDynamicControlStrip
} from "/widgets.js";
import { applySnapGridLayout } from "/views/layout-editor.js";

const TURRET_CONTROLS = [
  { actionName: "v_light_amplification_toggle", label: "Light Amplification" },
  { actionName: "v_weapon_gimbals_state_toggle", label: "Gimbals" },
  { actionName: "v_weapon_staggered_fire_toggle", label: "Staggered Fire" }
];

function buildTurretSkeleton(cardsHost) {
  // FLT-07: Role + Auto-Role Switch Card
  const roleCard = document.createElement("div");
  roleCard.className = "card";
  roleCard.dataset.widgetId = "turret-station-hud";
  roleCard.dataset.defaultSize = "L";
  roleCard.innerHTML = `<h2 class="card-title">FLT-07 · Role &amp; Turret Status</h2>`;

  const roleHeader = document.createElement("div");
  roleHeader.className = "role-hud-row";
  roleHeader.innerHTML = `
    <span class="role-pill">Detected Role: <strong class="turret-role-value">N/A</strong></span>
    <button type="button" class="btn btn-secondary desktop-only btn-auto-role-toggle">Auto-Role Switch: OFF</button>`;

  const turretStack = document.createElement("div");
  turretStack.className = "widget-stack";
  turretStack.append(
    createNumberCard({ id: "crew_role", label: "Crew / Seat", cadence: "slow" }),
    createStatusBadge({ id: "turret_light_amp", label: "Turret Light Amp", cadence: "fast" }),
    createStatusBadge({ id: "wpn_preset_name", label: "Active Preset", cadence: "fast" }),
    createNumberCard({ id: "wpn_ready_count", label: "Weapons Ready", cadence: "fast" }),
    createNumberCard({ id: "wpn_total_count", label: "Weapons Installed", cadence: "fast" }),
    createNumberCard({ id: "_gap_turret_ammo", label: "Turret Ammo / Heat %", kind: "placeholder", placeholderText: "N/A (Not in SDK)", cadence: "slow" })
  );

  const turretControls = document.createElement("div");
  turretControls.className = "actions-grid turret-controls-strip";
  roleCard.append(roleHeader, turretStack, turretControls);

  // Pilot G-Load & Boost Warning Indicators
  const dynamicsCard = document.createElement("div");
  dynamicsCard.className = "card";
  dynamicsCard.dataset.widgetId = "turret-countermeasures";
  dynamicsCard.dataset.defaultSize = "M";
  dynamicsCard.innerHTML = `<h2 class="card-title">Pilot G-Load &amp; Boost Warnings</h2>`;
  const dynStack = document.createElement("div");
  dynStack.className = "widget-stack";
  dynStack.append(
    createNumberCard({ id: "g_current", label: "G-Load", cadence: "fast" }),
    createNumberCard({ id: "g_max", label: "Peak G-Load", cadence: "fast" }),
    createBarGauge({ id: "boost_reserves", label: "Boost Reserves", cadence: "fast" }),
    createStatusBadge({ id: "boost_engaged", label: "Boost Active", cadence: "fast" }),
    createStatusBadge({ id: "boost_critical", label: "Boost Critical", cadence: "fast" }),
    createBarGauge({ id: "hull_health", label: "Hull Integrity", cadence: "fast" }),
    createBarGauge({ id: "shield_level", label: "Shield Level", cadence: "fast" })
  );
  dynamicsCard.appendChild(dynStack);

  // 10-System Annunciator Panel
  const annCard = document.createElement("div");
  annCard.className = "card";
  annCard.dataset.widgetId = "turret-weapons-readiness";
  annCard.dataset.defaultSize = "M";
  annCard.innerHTML = `<h2 class="card-title">10-System Annunciator Panel</h2>`;
  const annGrid = document.createElement("div");
  annGrid.className = "annunciator-grid";
  annGrid.append(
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
  );
  const wpnHeader = document.createElement("h3");
  wpnHeader.className = "sub-card-title";
  wpnHeader.textContent = "Gunner / Ship Weapon Readiness";
  const weaponList = document.createElement("div");
  weaponList.className = "weapons-list";
  annCard.append(annGrid, wpnHeader, weaponList);

  cardsHost.append(roleCard, dynamicsCard, annCard);
}

export function renderTurretView(container, frame, deps) {
  let cardsHost = container.querySelector(".telemetry-cards");
  if (!cardsHost) {
    container.innerHTML = `<div class="grid telemetry-cards"></div>`;
    cardsHost = container.querySelector(".telemetry-cards");
    buildTurretSkeleton(cardsHost);

    const toggleBtn = cardsHost.querySelector(".btn-auto-role-toggle");
    toggleBtn?.addEventListener("click", () => {
      deps.onToggleAutoRoleSwitch?.();
    });
    container.dataset.needsInitialPatch = "1";
  }

  const forceSlow = Boolean(deps.forceSlow || container.dataset.needsInitialPatch === "1");
  delete container.dataset.needsInitialPatch;

  const roleEl = cardsHost.querySelector(".turret-role-value");
  if (roleEl) {
    roleEl.textContent = deps.detectedRole || "N/A";
  }
  const toggleBtn = cardsHost.querySelector(".btn-auto-role-toggle");
  if (toggleBtn) {
    toggleBtn.classList.toggle("hidden", !deps.isDesktop);
    toggleBtn.textContent = `Auto-Role Switch: ${deps.autoRoleSwitchEnabled ? "ON" : "OFF"}`;
    toggleBtn.classList.toggle("btn-primary", Boolean(deps.autoRoleSwitchEnabled));
  }

  if (deps.patcher) {
    deps.patcher.patch(cardsHost, frame, deps.catalogMap, { forceSlow });
  }
  patchWeaponList(cardsHost.querySelector(".weapons-list"), frame);
  renderDynamicControlStrip(cardsHost.querySelector(".turret-controls-strip"), TURRET_CONTROLS, deps);

  if (deps.layoutOptions) {
    applySnapGridLayout(container, "turret", deps.layoutOptions);
  }
}
