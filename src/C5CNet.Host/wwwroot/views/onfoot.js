import {
  createBarGauge,
  createNumberCard,
  createStatusBadge,
  renderActionDeck
} from "/widgets.js";
import { applySnapGridLayout, buildCard } from "/views/layout-editor.js";

function buildOnFootSkeleton(cardsHost) {
  const identityCard = buildCard("Actor & Location", [
    createNumberCard({ id: "player_name", label: "Player", cadence: "slow" }),
    createStatusBadge({ id: "locomotion", label: "Locomotion", cadence: "slow" }),
    createStatusBadge({ id: "operator_mode", label: "Operator Mode", cadence: "slow" }),
    createNumberCard({ id: "crew_role", label: "Crew Role / Seat", cadence: "slow" }),
    createNumberCard({ id: "uec", label: "aUEC Balance", cadence: "slow" }),
    createNumberCard({ id: "crime_stat", label: "CrimeStat", cadence: "slow" }),
    createNumberCard({ id: "location_path", label: "Location", cadence: "slow" }),
    createNumberCard({ id: "jurisdiction", label: "Jurisdiction", cadence: "slow" }),
    createStatusBadge({ id: "armistice_zone", label: "Armistice Zone", cadence: "slow" })
  ], "widget-stack", "onfoot-location-wallet", "M");

  const vitalsCard = buildCard("Vitals & Environment", [
    createBarGauge({ id: "health", label: "Health", cadence: "slow" }),
    createBarGauge({ id: "oxygen", label: "Oxygen", cadence: "slow" }),
    createBarGauge({ id: "hunger", label: "Hunger", cadence: "slow" }),
    createBarGauge({ id: "thirst", label: "Thirst", cadence: "slow" }),
    createNumberCard({ id: "heart_rate", label: "Heart Rate", cadence: "slow" }),
    createNumberCard({ id: "body_temp", label: "Body Temp", cadence: "slow" }),
    createNumberCard({ id: "gravity", label: "Gravity", cadence: "slow" }),
    createStatusBadge({ id: "breathable", label: "Atmosphere", cadence: "slow" }),
    createNumberCard({ id: "ext_temp", label: "Ext Temp", cadence: "slow" })
  ], "widget-stack", "onfoot-vitals", "L");

  const missionAndDiagCard = buildCard("Tracked Contract & Diagnostics", [
    createNumberCard({ id: "tracked_contract", label: "Contract", cadence: "slow" }),
    createNumberCard({ id: "tracked_objective", label: "Objective", cadence: "slow" }),
    createNumberCard({ id: "fps", label: "Client FPS", cadence: "slow" }),
    createNumberCard({ id: "server_fps", label: "Server FPS", cadence: "slow" }),
    createNumberCard({ id: "ping", label: "Ping", cadence: "slow" }),
    createNumberCard({ id: "vram", label: "VRAM Used", cadence: "slow" }),
    createNumberCard({ id: "shard_name", label: "Shard", cadence: "slow" })
  ], "widget-stack", "onfoot-contract", "M");

  const gapsCard = buildCard("Alpha 5.0 Unexposed Slots", [
    createNumberCard({ id: "_gap_inventory", label: "Inventory / Backpack", kind: "placeholder", cadence: "slow" }),
    createNumberCard({ id: "_gap_mag_ammo", label: "Weapon Magazine Ammo", kind: "placeholder", cadence: "slow" }),
    createNumberCard({ id: "_gap_med_tiers", label: "Limb Medical Tiers", kind: "placeholder", cadence: "slow" }),
    createNumberCard({ id: "_gap_party", label: "Party / Squad Positions", kind: "placeholder", cadence: "slow" }),
    createNumberCard({ id: "_gap_rep", label: "Reputation Ranks", kind: "placeholder", cadence: "slow" })
  ], "widget-stack", "onfoot-environment", "M");

  cardsHost.append(identityCard, vitalsCard, missionAndDiagCard, gapsCard);
}

export function renderOnFootView(container, frame, deps) {
  let cardsHost = container.querySelector(".telemetry-cards");
  let actionsHost = container.querySelector(".actions-host");

  if (!cardsHost) {
    container.innerHTML = `<div class="grid telemetry-cards"></div><div class="grid actions-host" style="margin-top:12px;"></div>`;
    cardsHost = container.querySelector(".telemetry-cards");
    actionsHost = container.querySelector(".actions-host");
    buildOnFootSkeleton(cardsHost);
    container.dataset.needsInitialPatch = "1";
  }

  const forceSlow = Boolean(deps.forceSlow || container.dataset.needsInitialPatch === "1");
  delete container.dataset.needsInitialPatch;

  if (deps.patcher) {
    deps.patcher.patch(cardsHost, frame, deps.catalogMap, { forceSlow });
  }

  renderActionDeck(actionsHost, { ...deps, actionWidgetId: "onfoot-actions" });

  if (deps.layoutOptions) {
    applySnapGridLayout(container, "onfoot", deps.layoutOptions);
  }
}
