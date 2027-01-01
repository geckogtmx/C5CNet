export const MAX_HOLD_MS = 10000;
export const SLOW_PATCH_INTERVAL_MS = 250; // 4 Hz ceiling for vitals/environment/UEC/diagnostics

export function escapeHtml(text) {
  return String(text ?? "")
    .replaceAll("&", "&amp;")
    .replaceAll("<", "&lt;")
    .replaceAll(">", "&gt;")
    .replaceAll('"', "&quot;");
}

function ratioPct(val) {
  if (val === null || val === undefined || Number.isNaN(val)) return null;
  return Math.max(0, Math.min(100, val * 100));
}

function gaugeRatio(gauge) {
  if (!gauge || typeof gauge.current !== "number" || typeof gauge.max !== "number" || gauge.max <= 0) {
    return null;
  }
  return Math.max(0, Math.min(1, gauge.current / gauge.max));
}

const DEFAULT_FIELD_SPECS = {
  // --- Ship & Flight (Fast 20 Hz, identity Slow 4 Hz) ---
  ship_name: { id: "ship_name", label: "SHIP", longLabel: "Ship Name", kind: "enum", tier: "slow", zeroSentinel: "---", get: (f) => f?.flight?.shipName },
  class_name: { id: "class_name", label: "CLASS", longLabel: "Ship Class", kind: "enum", tier: "slow", zeroSentinel: "---", get: (f) => f?.flight?.className },
  manufacturer: { id: "manufacturer", label: "MFG", longLabel: "Manufacturer", kind: "enum", tier: "slow", zeroSentinel: "---", get: (f) => f?.flight?.manufacturer },
  vehicle_type: { id: "vehicle_type", label: "TYPE", longLabel: "Vehicle Type", kind: "enum", tier: "slow", zeroSentinel: "---", get: (f) => f?.flight?.vehicleType },
  master_mode: { id: "master_mode", label: "MODE", longLabel: "Master Mode", kind: "enum", tier: "fast", zeroSentinel: "---", get: (f) => f?.flight?.masterMode },
  hull_health: {
    id: "hull_health", label: "HULL", longLabel: "Hull Health", kind: "gauge", tier: "fast",
    unit: "%", precision: 0, transformMultiplier: 100,
    lowThresholds: { warning: 60, danger: 35, critical: 15 },
    get: (f) => f?.flight?.hullHealth,
    getRatio: (f) => (typeof f?.flight?.hullHealth === "number" ? f.flight.hullHealth : null)
  },
  shield_level: {
    id: "shield_level", label: "SHLD", longLabel: "Shield Level", kind: "gauge", tier: "fast",
    unit: "%", precision: 0, transformMultiplier: 100,
    lowThresholds: { warning: 55, danger: 30, critical: 10 },
    get: (f) => f?.flight?.shieldLevel,
    getRatio: (f) => (typeof f?.flight?.shieldLevel === "number" ? f.flight.shieldLevel : null)
  },
  speed: { id: "speed", label: "SPD", longLabel: "Speed", kind: "scalar", tier: "fast", unit: "m/s", precision: 0, get: (f) => f?.flight?.speedMps },
  altitude: { id: "altitude", label: "ALT", longLabel: "Altitude (ASL)", kind: "scalar", tier: "fast", unit: "m", precision: 0, get: (f) => f?.flight?.altitudeM },
  radar_alt: {
    id: "radar_alt", label: "RALT", longLabel: "Radar Altitude", kind: "scalar", tier: "fast",
    unit: "m", precision: 0, lowThresholds: { warning: 50, danger: 20, critical: 8 },
    get: (f) => f?.flight?.radarAltitudeM
  },
  v_speed: { id: "v_speed", label: "VSPD", longLabel: "Vertical Speed", kind: "scalar", tier: "fast", unit: "m/s", precision: 1, get: (f) => f?.flight?.verticalSpeedMps },
  heading: { id: "heading", label: "HDG", longLabel: "Heading", kind: "scalar", tier: "fast", unit: "°", precision: 0, get: (f) => f?.flight?.headingDeg },
  g_meter: {
    id: "g_meter", label: "G", longLabel: "G-Load", kind: "scalar", tier: "fast",
    unit: "G", precision: 2, highThresholds: { warning: 5.5, danger: 7.5, critical: 9.5 },
    get: (f) => f?.flight?.gMeter?.current
  },
  hydrogen_fuel: {
    id: "hydrogen_fuel", label: "H2", longLabel: "Hydrogen Fuel", kind: "gauge", tier: "fast",
    unit: "%", precision: 0, transformMultiplier: 100,
    lowThresholds: { warning: 30, danger: 15, critical: 5 },
    get: (f) => f?.flight?.hydrogenFuel,
    getRatio: (f) => (typeof f?.flight?.hydrogenFuel === "number" ? f.flight.hydrogenFuel : null)
  },
  quantum_fuel: {
    id: "quantum_fuel", label: "QT FUEL", longLabel: "Quantum Fuel", kind: "gauge", tier: "fast",
    unit: "%", precision: 0, transformMultiplier: 100,
    lowThresholds: { warning: 25, danger: 12, critical: 4 },
    get: (f) => f?.flight?.quantumFuel,
    getRatio: (f) => (typeof f?.flight?.quantumFuel === "number" ? f.flight.quantumFuel : null)
  },
  boost_reserves: {
    id: "boost_reserves", label: "BOOST", longLabel: "Boost Reserves", kind: "gauge", tier: "fast",
    unit: "%", precision: 0, transformMultiplier: 100,
    lowThresholds: { warning: 25, danger: 12, critical: 5 },
    get: (f) => f?.flight?.boostReserves,
    getRatio: (f) => (typeof f?.flight?.boostReserves === "number" ? f.flight.boostReserves : null)
  },
  veh_name: { id: "veh_name", label: "SHIP", longLabel: "Vehicle Name", kind: "enum", tier: "slow", zeroSentinel: "---", get: (f) => f?.flight?.shipName },
  veh_class: { id: "veh_class", label: "CLASS", longLabel: "Vehicle Class", kind: "enum", tier: "slow", zeroSentinel: "---", get: (f) => f?.flight?.className },
  veh_manufacturer: { id: "veh_manufacturer", label: "MFR", longLabel: "Manufacturer", kind: "enum", tier: "slow", zeroSentinel: "---", get: (f) => f?.flight?.manufacturer },
  veh_type: { id: "veh_type", label: "TYPE", longLabel: "Vehicle Type", kind: "enum", tier: "slow", zeroSentinel: "---", get: (f) => f?.flight?.vehicleType },
  h2_fuel: {
    id: "h2_fuel", label: "H2 FUEL", longLabel: "Hydrogen Fuel", kind: "gauge", tier: "fast",
    unit: "%", precision: 0, transformMultiplier: 100,
    lowThresholds: { warning: 50, danger: 20 },
    get: (f) => f?.flight?.hydrogenFuel,
    getRatio: (f) => (typeof f?.flight?.hydrogenFuel === "number" ? f.flight.hydrogenFuel : null)
  },
  qt_fuel: {
    id: "qt_fuel", label: "Q FUEL", longLabel: "Quantum Fuel", kind: "gauge", tier: "fast",
    unit: "%", precision: 0, transformMultiplier: 100,
    lowThresholds: { warning: 50, danger: 20 },
    get: (f) => f?.flight?.quantumFuel,
    getRatio: (f) => (typeof f?.flight?.quantumFuel === "number" ? f.flight.quantumFuel : null)
  },
  boost_engaged: { id: "boost_engaged", label: "BST ACT", longLabel: "Boost Engaged", kind: "bool", tier: "fast", boolOnWord: "BOOST", boolOffWord: "IDLE", get: (f) => f?.flight?.boostEngaged },
  boost_critical: { id: "boost_critical", label: "BST CRIT", longLabel: "Boost Critical", kind: "bool", tier: "fast", boolOnWord: "CRITICAL", boolOffWord: "NO", get: (f) => f?.flight?.boostCritical },
  g_current: {
    id: "g_current", label: "G", longLabel: "G-Force", kind: "scalar", tier: "fast",
    unit: "G", precision: 1, highThresholds: { warning: 5.5, danger: 7.5, critical: 9.5 },
    get: (f) => f?.flight?.gMeter?.current
  },
  g_max: { id: "g_max", label: "G MAX", longLabel: "Peak G-Force", kind: "scalar", tier: "fast", unit: "G", precision: 1, get: (f) => f?.flight?.gMeter?.max },
  doors_open: { id: "doors_open", label: "DOORS", longLabel: "Doors", kind: "enum", tier: "fast", toggleActionName: "v_toggle_all_doors", get: (f) => f?.flight?.doorOpenState },
  doors_lock: { id: "doors_lock", label: "DOORLCK", longLabel: "Door Locks", kind: "enum", tier: "fast", toggleActionName: "v_toggle_all_doorlocks", get: (f) => f?.flight?.doorLockState },
  gear: { id: "gear", label: "GEAR", longLabel: "Landing Gear", kind: "enum", tier: "fast", zeroSentinel: "---", get: (f) => f?.flight?.gearState },
  vtol: { id: "vtol", label: "VTOL", longLabel: "VTOL State", kind: "enum", tier: "fast", zeroSentinel: "---", get: (f) => f?.flight?.vtolState },
  lights: { id: "lights", label: "LIGHTS", longLabel: "Exterior Lights", kind: "bool", tier: "fast", boolOnWord: "ON", boolOffWord: "OFF", get: (f) => f?.flight?.lightsEnabled },
  landed: { id: "landed", label: "LANDED", longLabel: "Landed", kind: "bool", tier: "fast", boolOnWord: "YES", boolOffWord: "NO", get: (f) => f?.flight?.isLanded },
  coupled: { id: "coupled", label: "COUPLED", longLabel: "Coupled Mode", kind: "availability", tier: "fast", get: (f) => f?.flight?.coupled },
  cruise: { id: "cruise", label: "CRUISE", longLabel: "Cruise Control", kind: "availability", tier: "fast", get: (f) => f?.flight?.cruiseMode },
  speed_limiter: { id: "speed_limiter", label: "LIM", longLabel: "Speed Limiter", kind: "availability", tier: "fast", get: (f) => f?.flight?.speedLimiter },
  gsafe: { id: "gsafe", label: "GSAFE", longLabel: "G-Safe", kind: "availability", tier: "fast", get: (f) => f?.flight?.gSafe },
  esp: { id: "esp", label: "ESP", longLabel: "ESP", kind: "availability", tier: "fast", get: (f) => f?.flight?.esp },
  qt_state: { id: "qt_state", label: "QT", longLabel: "Quantum State", kind: "enum", tier: "fast", zeroSentinel: "---", get: (f) => f?.flight?.quantumState },
  qt_dest: { id: "qt_dest", label: "DEST", longLabel: "Quantum Destination", kind: "enum", tier: "fast", zeroSentinel: "---", get: (f) => f?.flight?.quantumDestination },
  qt_eta: { id: "qt_eta", label: "QT ETA", longLabel: "Quantum ETA", kind: "scalar", tier: "fast", unit: "s", precision: 0, get: (f) => f?.flight?.quantumEtaSeconds },

  // --- Power (Fast 20 Hz) ---
  pwr_powerplants: { id: "pwr_powerplants", label: "PWR", longLabel: "Powerplants", kind: "bool", tier: "fast", boolOnWord: "ON", boolOffWord: "OFF", get: (f) => f?.flight?.power?.powerplants },
  pwr_engines: { id: "pwr_engines", label: "ENG", longLabel: "Engines", kind: "bool", tier: "fast", toggleActionName: "v_power_toggle_thrusters", boolOnWord: "ON", boolOffWord: "OFF", get: (f) => f?.flight?.power?.engines },
  pwr_weapons: { id: "pwr_weapons", label: "WPN", longLabel: "Weapons Power", kind: "bool", tier: "fast", toggleActionName: "v_power_toggle_weapons", boolOnWord: "ON", boolOffWord: "OFF", get: (f) => f?.flight?.power?.weapons },
  pwr_shields: { id: "pwr_shields", label: "SHLD", longLabel: "Shield Generators", kind: "bool", tier: "fast", toggleActionName: "v_power_toggle_shields", boolOnWord: "ON", boolOffWord: "OFF", get: (f) => f?.flight?.power?.shieldGenerators },
  pwr_coolers: { id: "pwr_coolers", label: "COOL", longLabel: "Coolers", kind: "bool", tier: "fast", boolOnWord: "ON", boolOffWord: "OFF", get: (f) => f?.flight?.power?.coolers },
  pwr_life_support: { id: "pwr_life_support", label: "LIFE SUP", longLabel: "Life Support", kind: "bool", tier: "fast", boolOnWord: "ON", boolOffWord: "OFF", get: (f) => f?.flight?.power?.lifeSupport },
  pwr_sensors: { id: "pwr_sensors", label: "SENSORS", longLabel: "Sensors", kind: "bool", tier: "fast", boolOnWord: "ON", boolOffWord: "OFF", get: (f) => f?.flight?.power?.sensors },
  pwr_all: {
    id: "pwr_all", label: "PWR ALL", longLabel: "All Power Systems", kind: "bool", tier: "fast",
    toggleActionName: "v_power_toggle", boolOnWord: "ON", boolOffWord: "OFF",
    get: (f) => {
      const p = f?.flight?.power;
      if (!p) return null;
      return Boolean(p.powerplants && p.engines && p.weapons && p.coolers && p.shieldGenerators);
    }
  },

  // --- Weapons & Turret (Fast 20 Hz) ---
  wpn_preset_name: { id: "wpn_preset_name", label: "WPN GRP", longLabel: "Weapon Preset", kind: "enum", tier: "fast", zeroSentinel: "---", get: (f) => f?.weapons?.presetName },
  wpn_ready_count: { id: "wpn_ready_count", label: "RDY", longLabel: "Weapons Ready", kind: "count", tier: "fast", precision: 0, get: (f) => (f?.weapons?.weapons ? f.weapons.weapons.filter((w) => w.readyToFire).length : null) },
  wpn_total_count: { id: "wpn_total_count", label: "WPNS", longLabel: "Weapons Total", kind: "count", tier: "fast", precision: 0, get: (f) => (f?.weapons?.weapons ? f.weapons.weapons.length : null) },
  wpn_decoys: { id: "wpn_decoys", label: "DECOY", longLabel: "Decoy Charges", kind: "count", tier: "fast", precision: 0, get: (f) => f?.weapons?.decoyCount },
  wpn_noise: { id: "wpn_noise", label: "NOISE", longLabel: "Noise Charges", kind: "count", tier: "fast", precision: 0, get: (f) => f?.weapons?.noiseCount },
  wpn_gimbal: { id: "wpn_gimbal", label: "GIMBAL", longLabel: "Weapon Gimbals", kind: "bool", tier: "fast", toggleActionName: "v_weapon_gimbals_state_toggle", invertToggle: true, boolOnWord: "FREE", boolOffWord: "LOCKED", get: (f) => f?.weapons?.settings?.gimbalsLocked },
  wpn_stagger: { id: "wpn_stagger", label: "STAGGER", longLabel: "Staggered Fire", kind: "bool", tier: "fast", toggleActionName: "v_weapon_staggered_fire_toggle", boolOnWord: "ON", boolOffWord: "OFF", get: (f) => f?.weapons?.settings?.staggeredFire },
  wpn_lag_pip: { id: "wpn_lag_pip", label: "LEAD/LAG", longLabel: "Lag Pips", kind: "bool", tier: "fast", toggleActionName: "v_weapon_pip_toggle_lead_lag", boolOnWord: "LAG", boolOffWord: "LEAD", get: (f) => f?.weapons?.settings?.useLagPips },
  wpn_single_pip: { id: "wpn_single_pip", label: "PIP MODE", longLabel: "Single Pip Mode", kind: "bool", tier: "fast", toggleActionName: "v_weapon_pip_combination_type_toggle", boolOnWord: "SINGLE", boolOffWord: "MULTI", get: (f) => f?.weapons?.settings?.useSinglePips },
  wpn_prec_lines: { id: "wpn_prec_lines", label: "PREC LN", longLabel: "Precision Lines", kind: "bool", tier: "fast", toggleActionName: "v_weapon_pip_prec_line_toggle", boolOnWord: "ON", boolOffWord: "OFF", get: (f) => f?.weapons?.settings?.precisionLines },
  wpn_pip_fade: { id: "wpn_pip_fade", label: "PIP FADE", longLabel: "Fading Pips", kind: "bool", tier: "fast", toggleActionName: "v_weapon_pip_fade_toggle", boolOnWord: "ON", boolOffWord: "OFF", get: (f) => f?.weapons?.settings?.useFadingPips },
  wpn_magnified: { id: "wpn_magnified", label: "MAGNIFY", longLabel: "Magnified UI", kind: "bool", tier: "fast", toggleActionName: "v_weapon_ui_scale_toggle", boolOnWord: "ON", boolOffWord: "OFF", get: (f) => f?.weapons?.settings?.magnifiedUi },
  turret_light_amp: { id: "turret_light_amp", label: "TUR LAMP", longLabel: "Turret Light Amp", kind: "bool", tier: "fast", toggleActionName: "v_light_amplification_toggle", boolOnWord: "ON", boolOffWord: "OFF", get: (f) => f?.turret?.lightAmplification ?? f?.flight?.flightLightAmplification },

  // --- Annunciators (Fast 20 Hz) ---
  ann_pwr: { id: "ann_pwr", label: "PWR", longLabel: "Power Annunciator", kind: "annunciator", tier: "fast", get: (f) => f?.flight?.annunciators?.pwr },
  ann_wpn: { id: "ann_wpn", label: "WPN", longLabel: "Weapon Annunciator", kind: "annunciator", tier: "fast", get: (f) => f?.flight?.annunciators?.wpn },
  ann_thr: { id: "ann_thr", label: "THR", longLabel: "Thruster Annunciator", kind: "annunciator", tier: "fast", get: (f) => f?.flight?.annunciators?.thr },
  ann_shld: { id: "ann_shld", label: "SHLD", longLabel: "Shield Annunciator", kind: "annunciator", tier: "fast", get: (f) => f?.flight?.annunciators?.shld },
  ann_cool: { id: "ann_cool", label: "COOL", longLabel: "Cooler Annunciator", kind: "annunciator", tier: "fast", get: (f) => f?.flight?.annunciators?.cool },
  ann_qdrv: { id: "ann_qdrv", label: "QDRV", longLabel: "Quantum Annunciator", kind: "annunciator", tier: "fast", get: (f) => f?.flight?.annunciators?.qdrv },
  ann_radr: { id: "ann_radr", label: "RADR", longLabel: "Radar Annunciator", kind: "annunciator", tier: "fast", get: (f) => f?.flight?.annunciators?.radr },
  ann_prox: { id: "ann_prox", label: "PROX", longLabel: "Proximity Annunciator", kind: "annunciator", tier: "fast", get: (f) => f?.flight?.annunciators?.prox },
  ann_hit: { id: "ann_hit", label: "HIT", longLabel: "Incoming Hit", kind: "annunciator", tier: "fast", get: (f) => f?.flight?.annunciators?.hit },
  ann_misl: { id: "ann_misl", label: "MISL", longLabel: "Missile Warning", kind: "annunciator", tier: "fast", get: (f) => f?.flight?.annunciators?.misl },

  // --- Actor Vitals, Location, Economy (Slow 4 Hz) ---
  player_name: { id: "player_name", label: "PILOT", longLabel: "Player Name", kind: "enum", tier: "slow", zeroSentinel: "---", get: (f) => f?.actor?.playerName },
  locomotion: { id: "locomotion", label: "LOCO", longLabel: "Locomotion", kind: "enum", tier: "slow", zeroSentinel: "---", get: (f) => f?.actor?.locomotion },
  operator_mode: { id: "operator_mode", label: "OP MODE", longLabel: "Operator Mode", kind: "enum", tier: "slow", zeroSentinel: "---", get: (f) => f?.actor?.operatorMode },
  crew_role: { id: "crew_role", label: "ROLE", longLabel: "Crew Role / Seat", kind: "enum", tier: "slow", zeroSentinel: "---", get: (f) => f?.actor?.crewRole || f?.actor?.seatName },
  uec: { id: "uec", label: "aUEC", longLabel: "aUEC Balance", kind: "count", tier: "slow", unit: "aUEC", precision: 0, zeroSentinel: "---", get: (f) => f?.actor?.uecBalance },
  crime_stat: { id: "crime_stat", label: "CS", longLabel: "CrimeStat", kind: "count", tier: "slow", precision: 0, highThresholds: { warning: 1, danger: 3, critical: 4 }, get: (f) => f?.actor?.crimeStat },
  location_path: {
    id: "location_path", label: "LOC", longLabel: "Location", kind: "enum", tier: "slow", zeroSentinel: "---",
    get: (f) => (f?.actor?.locationHierarchy?.length ? f.actor.locationHierarchy.join(" / ") : null)
  },
  location: {
    id: "location", label: "LOC", longLabel: "Location", kind: "enum", tier: "slow", zeroSentinel: "---",
    get: (f) => (f?.actor?.locationHierarchy?.length ? f.actor.locationHierarchy[f.actor.locationHierarchy.length - 1] : null)
  },
  jurisdiction: { id: "jurisdiction", label: "LAW", longLabel: "Jurisdiction", kind: "enum", tier: "slow", zeroSentinel: "---", get: (f) => f?.actor?.jurisdiction },
  armistice_zone: { id: "armistice_zone", label: "ARMISTICE", longLabel: "Armistice Zone", kind: "bool", tier: "slow", boolOnWord: "ARMISTICE", boolOffWord: "OPEN", get: (f) => f?.actor?.armisticeZone },
  health: {
    id: "health", label: "HEALTH", longLabel: "Health", kind: "gauge", tier: "slow",
    unit: "%", precision: 0,
    lowThresholds: { warning: 65, danger: 35, critical: 15 },
    get: (f) => f?.actor?.health,
    getRatio: (f) => gaugeRatio(f?.actor?.health)
  },
  oxygen: {
    id: "oxygen", label: "O2", longLabel: "Oxygen", kind: "gauge", tier: "slow",
    unit: "%", precision: 0,
    lowThresholds: { warning: 50, danger: 25, critical: 10 },
    get: (f) => f?.actor?.oxygen,
    getRatio: (f) => gaugeRatio(f?.actor?.oxygen)
  },
  hunger: {
    id: "hunger", label: "FOOD", longLabel: "Hunger", kind: "gauge", tier: "slow",
    unit: "%", precision: 0,
    lowThresholds: { warning: 40, danger: 20, critical: 8 },
    get: (f) => f?.actor?.hunger,
    getRatio: (f) => gaugeRatio(f?.actor?.hunger)
  },
  thirst: {
    id: "thirst", label: "WATER", longLabel: "Thirst", kind: "gauge", tier: "slow",
    unit: "%", precision: 0,
    lowThresholds: { warning: 40, danger: 20, critical: 8 },
    get: (f) => f?.actor?.thirst,
    getRatio: (f) => gaugeRatio(f?.actor?.thirst)
  },
  heart_rate: { id: "heart_rate", label: "HR", longLabel: "Heart Rate", kind: "scalar", tier: "slow", unit: "bpm", precision: 0, get: (f) => f?.actor?.heartRateBpm },
  body_temp: {
    id: "body_temp", label: "BODY TMP", longLabel: "Body Temp", kind: "scalar", tier: "slow",
    unit: "°C", precision: 1, lowThresholds: { warning: 35.5, danger: 34.5 }, highThresholds: { warning: 38, danger: 39, critical: 40 },
    get: (f) => f?.actor?.bodyTemperatureC?.current
  },
  gravity: { id: "gravity", label: "GRAV", longLabel: "Gravity", kind: "scalar", tier: "slow", unit: "G", precision: 2, get: (f) => f?.actor?.gravityG },
  breathable: { id: "breathable", label: "ATMO", longLabel: "Atmosphere", kind: "bool", tier: "slow", boolOnWord: "BREATHABLE", boolOffWord: "HAZARDOUS", get: (f) => f?.actor?.breathableAtmosphere },
  ext_temp: {
    id: "ext_temp", label: "EXT TMP", longLabel: "External Temp", kind: "scalar", tier: "slow",
    unit: "°C", precision: 1, lowThresholds: { warning: -20 }, highThresholds: { warning: 40 },
    get: (f) => f?.actor?.externalTemperatureC
  },
  tracked_contract: { id: "tracked_contract", label: "CONTRACT", longLabel: "Contract", kind: "enum", tier: "slow", zeroSentinel: "---", get: (f) => f?.actor?.trackedContractTitle },
  tracked_objective: { id: "tracked_objective", label: "OBJ", longLabel: "Objective", kind: "enum", tier: "slow", zeroSentinel: "---", get: (f) => f?.actor?.trackedContractObjective },

  // --- Diagnostics (Slow 4 Hz) ---
  fps: { id: "fps", label: "FPS", longLabel: "Client FPS", kind: "scalar", tier: "slow", unit: "fps", precision: 0, get: (f) => f?.diagnostics?.clientFps },
  server_fps: { id: "server_fps", label: "SRV FPS", longLabel: "Server FPS", kind: "scalar", tier: "slow", unit: "fps", precision: 1, get: (f) => f?.diagnostics?.serverFps },
  ping: { id: "ping", label: "PING", longLabel: "Ping", kind: "scalar", tier: "slow", unit: "ms", precision: 0, highThresholds: { warning: 120, danger: 200 }, get: (f) => f?.diagnostics?.pingMs },
  vram: { id: "vram", label: "VRAM", longLabel: "VRAM Used", kind: "count", tier: "slow", unit: "MB", precision: 0, get: (f) => f?.diagnostics?.vramUsedMb },
  shard_name: { id: "shard_name", label: "SHARD", longLabel: "Shard", kind: "enum", tier: "slow", zeroSentinel: "---", get: (f) => f?.diagnostics?.shardName }
};

function normalizeCadence(rawTier, fallbackTier = "fast") {
  if (rawTier === undefined || rawTier === null) return fallbackTier;
  if (rawTier === 1 || String(rawTier).toLowerCase().includes("slow") || String(rawTier).includes("4")) {
    return "slow";
  }
  return "fast";
}

function normalizeThresholds(raw) {
  if (!raw || typeof raw !== "object") return null;
  return {
    warning: raw.warning ?? raw.Warning ?? null,
    danger: raw.danger ?? raw.Danger ?? null,
    critical: raw.critical ?? raw.Critical ?? null
  };
}

export function normalizeCatalog(catalogEntries) {
  const map = new Map();
  for (const [id, spec] of Object.entries(DEFAULT_FIELD_SPECS)) {
    map.set(id, { ...spec });
  }

  if (Array.isArray(catalogEntries)) {
    for (const entry of catalogEntries) {
      if (!entry || !entry.id) continue;
      const base = map.get(entry.id) || { id: entry.id, kind: "scalar", tier: "fast" };
      map.set(entry.id, {
        ...base,
        id: entry.id,
        label: entry.label || base.label || entry.id,
        longLabel: entry.longLabel || base.longLabel || entry.label || entry.id,
        unit: entry.unit ?? base.unit ?? "",
        precision: entry.precision ?? base.precision ?? 1,
        transformMultiplier: entry.transformMultiplier ?? base.transformMultiplier ?? 1,
        zeroSentinel: entry.zeroSentinel ?? base.zeroSentinel ?? null,
        boolOnWord: entry.boolOnWord ?? base.boolOnWord ?? "ON",
        boolOffWord: entry.boolOffWord ?? base.boolOffWord ?? "OFF",
        invertToggle: entry.invertToggle ?? base.invertToggle ?? false,
        levels: entry.levels ?? base.levels ?? null,
        lowThresholds: normalizeThresholds(entry.lowThresholds) || base.lowThresholds || null,
        highThresholds: normalizeThresholds(entry.highThresholds) || base.highThresholds || null,
        tier: normalizeCadence(entry.cadenceTier, base.tier || "fast")
      });
    }
  }

  return map;
}

function evaluateThresholds(val, low, high) {
  if (typeof val !== "number" || Number.isNaN(val)) return "off";
  if (low) {
    if (low.critical !== null && val <= low.critical) return "critical";
    if (low.danger !== null && val <= low.danger) return "danger";
    if (low.warning !== null && val <= low.warning) return "warning";
  }
  if (high) {
    if (high.critical !== null && val >= high.critical) return "critical";
    if (high.danger !== null && val >= high.danger) return "danger";
    if (high.warning !== null && val >= high.warning) return "warning";
  }
  return "nominal";
}

function formatNumeric(val, precision = 1, unit = "") {
  const numText = Number.isInteger(val) && precision === 0
    ? String(Math.round(val))
    : Number(val).toFixed(precision);
  return unit ? `${numText} ${unit}` : numText;
}

export function resolveFieldValue(fieldId, frame, catalogMap, overrideSpec = null) {
  const catalogSpec = catalogMap instanceof Map ? catalogMap.get(fieldId) : null;
  const spec = overrideSpec ? { ...(catalogSpec || {}), ...overrideSpec } : catalogSpec;

  if (!spec) {
    return {
      id: fieldId,
      label: fieldId,
      longLabel: fieldId,
      tier: "fast",
      isAvailable: false,
      displayText: "N/A",
      numericText: "N/A",
      unit: "",
      ratio: null,
      isActive: false,
      alertState: "off",
      isPlaceholder: false
    };
  }

  if (spec.kind === "placeholder" || spec.placeholderText) {
    const labelText = spec.longLabel || spec.label || fieldId;
    const text = spec.placeholderText || "PLACEHOLDER";
    return {
      id: fieldId,
      label: labelText,
      longLabel: labelText,
      tier: "slow",
      isAvailable: false,
      displayText: text,
      numericText: text,
      unit: "",
      ratio: null,
      isActive: false,
      alertState: "placeholder",
      isPlaceholder: true
    };
  }

  const raw = spec.get ? spec.get(frame) : null;
  const baseResult = {
    id: fieldId,
    label: spec.longLabel || spec.label,
    shortLabel: spec.label || spec.longLabel,
    tier: normalizeCadence(spec.tier, "fast"),
    unit: spec.unit || "",
    isPlaceholder: false
  };

  if (spec.kind === "annunciator") {
    if (!raw) {
      return { ...baseResult, isAvailable: false, displayText: "OFF", numericText: "OFF", ratio: null, isActive: false, alertState: "off" };
    }
    const alertMap = {
      Nominal: "nominal",
      MinorOn: "caution",
      MinorFlashing: "warning",
      MajorOn: "danger",
      MajorFlashing: "critical"
    };
    const alertState = alertMap[raw] || "off";
    return {
      ...baseResult,
      isAvailable: true,
      displayText: raw,
      numericText: raw,
      ratio: null,
      isActive: alertState !== "off",
      alertState
    };
  }

  if (spec.kind === "availability") {
    if (!raw || typeof raw !== "object") {
      return { ...baseResult, isAvailable: false, displayText: "N/A", numericText: "N/A", ratio: null, isActive: false, alertState: "off" };
    }
    if (!raw.enabled) {
      return { ...baseResult, isAvailable: false, displayText: "DIS", numericText: "DIS", ratio: null, isActive: false, alertState: "off" };
    }
    const active = spec.invertToggle ? !raw.active : Boolean(raw.active);
    return {
      ...baseResult,
      isAvailable: true,
      displayText: active ? "ACTIVE" : "STANDBY",
      numericText: active ? "ACTIVE" : "STANDBY",
      ratio: null,
      isActive: active,
      alertState: active ? "nominal" : "off"
    };
  }

  if (spec.kind === "bool") {
    if (raw === null || raw === undefined) {
      return { ...baseResult, isAvailable: false, displayText: "N/A", numericText: "N/A", ratio: null, isActive: false, alertState: "off" };
    }
    const effective = spec.invertToggle ? !raw : Boolean(raw);
    const word = effective ? (spec.boolOnWord || "ON") : (spec.boolOffWord || "OFF");
    return {
      ...baseResult,
      isAvailable: true,
      displayText: word,
      numericText: word,
      ratio: null,
      isActive: effective,
      alertState: effective ? "nominal" : "off"
    };
  }

  if (spec.kind === "enum") {
    if (raw === null || raw === undefined || raw === "" || (spec.zeroSentinel && String(raw).toLowerCase() === "unknown")) {
      return { ...baseResult, isAvailable: false, displayText: "N/A", numericText: "N/A", ratio: null, isActive: false, alertState: "off" };
    }
    return {
      ...baseResult,
      isAvailable: true,
      displayText: String(raw),
      numericText: String(raw),
      ratio: null,
      isActive: true,
      alertState: "nominal"
    };
  }

  // Gauge object ({ current, max }) vs normalized 0..1 ratio vs scalar number
  if (raw && typeof raw === "object" && typeof raw.current === "number" && typeof raw.max === "number") {
    const ratio = spec.getRatio ? spec.getRatio(frame) : gaugeRatio(raw);
    const pct = ratio !== null ? ratio * 100 : null;
    const alertState = evaluateThresholds(pct, spec.lowThresholds, spec.highThresholds);
    const displayText = `${raw.current.toFixed(1)} / ${raw.max.toFixed(1)}`;
    return {
      ...baseResult,
      isAvailable: true,
      displayText,
      numericText: displayText,
      ratio,
      isActive: true,
      alertState
    };
  }

  if (raw === null || raw === undefined || Number.isNaN(Number(raw))) {
    return { ...baseResult, isAvailable: false, displayText: "N/A", numericText: "N/A", ratio: null, isActive: false, alertState: "off" };
  }

  const scaled = Number(raw) * (spec.transformMultiplier ?? 1);
  const precision = spec.precision ?? 1;
  const formatted = formatNumeric(scaled, precision, spec.unit || "");
  const ratio = spec.getRatio
    ? spec.getRatio(frame)
    : (spec.kind === "gauge" ? Math.max(0, Math.min(1, scaled / 100)) : null);
  const alertState = evaluateThresholds(scaled, spec.lowThresholds, spec.highThresholds);

  return {
    ...baseResult,
    isAvailable: true,
    displayText: formatted,
    numericText: formatNumeric(scaled, precision, ""),
    ratio,
    isActive: true,
    alertState
  };
}

function setAlertDataset(el, resolved) {
  if (resolved.isPlaceholder) {
    el.dataset.state = "placeholder";
  } else if (!resolved.isAvailable) {
    el.dataset.state = "na";
  } else {
    el.dataset.state = resolved.alertState || "nominal";
  }
}

export function createNumberCard(spec) {
  const row = document.createElement("div");
  row.className = "widget widget-number-card";
  row.dataset.widget = "number-card";
  row.dataset.fieldId = spec.id;
  row.dataset.cadence = spec.cadence || "fast";

  if (spec.kind === "placeholder") {
    row.dataset.widgetKind = "placeholder";
    if (spec.placeholderText) {
      row.dataset.placeholderText = spec.placeholderText;
    }
  }

  const labelEl = document.createElement("span");
  labelEl.className = "kv-key widget-label";
  labelEl.textContent = spec.label || spec.id;

  const valueEl = document.createElement("span");
  valueEl.className = `kv-val widget-value${spec.kind === "placeholder" ? " placeholder" : " na"}`;
  valueEl.textContent = spec.kind === "placeholder" ? (spec.placeholderText || "PLACEHOLDER") : "N/A";

  row.append(labelEl, valueEl);
  return row;
}
export const NumberCard = createNumberCard;

export function createBarGauge(spec) {
  const row = document.createElement("div");
  row.className = "widget widget-bar-gauge";
  row.dataset.widget = "bar-gauge";
  row.dataset.fieldId = spec.id;
  row.dataset.cadence = spec.cadence || "fast";

  const headerEl = document.createElement("div");
  headerEl.className = "bar-gauge-head";

  const labelEl = document.createElement("span");
  labelEl.className = "kv-key widget-label";
  labelEl.textContent = spec.label || spec.id;

  const valueEl = document.createElement("span");
  valueEl.className = "kv-val widget-value na";
  valueEl.textContent = "N/A";

  headerEl.append(labelEl, valueEl);

  const trackEl = document.createElement("div");
  trackEl.className = "bar-track";

  const fillEl = document.createElement("div");
  fillEl.className = "bar-fill";
  fillEl.style.width = "0%";

  trackEl.appendChild(fillEl);
  row.append(headerEl, trackEl);
  return row;
}
export const BarGauge = createBarGauge;

export function createStatusBadge(spec) {
  const row = document.createElement("div");
  row.className = "widget widget-status-badge";
  row.dataset.widget = "status-badge";
  row.dataset.fieldId = spec.id;
  row.dataset.cadence = spec.cadence || "fast";

  const labelEl = document.createElement("span");
  labelEl.className = "kv-key widget-label";
  labelEl.textContent = spec.label || spec.id;

  const pillEl = document.createElement("span");
  pillEl.className = "status-pill widget-value na";
  pillEl.textContent = "N/A";

  row.append(labelEl, pillEl);
  return row;
}
export const StatusBadge = createStatusBadge;

export function createAnnunciatorPill(spec) {
  const pill = document.createElement("div");
  pill.className = "widget widget-annunciator-pill ann-off";
  pill.dataset.widget = "annunciator-pill";
  pill.dataset.fieldId = spec.id;
  pill.dataset.cadence = spec.cadence || "fast";

  const titleEl = document.createElement("span");
  titleEl.className = "ann-label";
  titleEl.textContent = spec.shortLabel || spec.label || spec.id;

  const stateEl = document.createElement("span");
  stateEl.className = "ann-state widget-value";
  stateEl.textContent = "OFF";

  pill.append(titleEl, stateEl);
  return pill;
}
export const AnnunciatorPill = createAnnunciatorPill;

export function createActionButton(actionSpec, onTrigger) {
  const actionName = actionSpec.actionName || "";
  const label = actionSpec.label || actionName;
  const holdable = Boolean(actionSpec.holdable);

  const btn = document.createElement("button");
  btn.type = "button";
  btn.className = holdable ? "action-btn action-btn-holdable" : "action-btn";
  btn.dataset.action = actionName;
  btn.dataset.holdable = holdable ? "1" : "0";

  const ringRadius = 11;
  const circumference = 2 * Math.PI * ringRadius;

  if (holdable) {
    btn.innerHTML = `
      <svg class="hold-ring" viewBox="0 0 28 28" aria-hidden="true">
        <circle class="hold-ring-track" cx="14" cy="14" r="${ringRadius}"></circle>
        <circle class="hold-ring-progress" cx="14" cy="14" r="${ringRadius}"></circle>
      </svg>
      <span class="action-btn-label">${escapeHtml(label)}</span>
      <span class="action-hold-tag">HOLD</span>`;

    const fgCircle = btn.querySelector(".hold-ring-progress");
    const tagEl = btn.querySelector(".action-hold-tag");
    fgCircle.style.strokeDasharray = String(circumference);
    fgCircle.style.strokeDashoffset = String(circumference);

    let activePointerId = null;
    let holdStartMs = 0;
    let rafId = 0;
    let suppressNextClick = false;

    const resetRing = () => {
      if (rafId) {
        cancelAnimationFrame(rafId);
        rafId = 0;
      }
      btn.classList.remove("holding");
      tagEl.textContent = "HOLD";
      fgCircle.style.strokeDashoffset = String(circumference);
      activePointerId = null;
    };

    const tickRing = () => {
      if (activePointerId === null) return;
      const elapsed = Math.min(MAX_HOLD_MS, Math.max(0, performance.now() - holdStartMs));
      const fraction = elapsed / MAX_HOLD_MS;
      fgCircle.style.strokeDashoffset = String(circumference * (1 - fraction));
      tagEl.textContent = `${Math.round(elapsed)}ms`;
      if (elapsed < MAX_HOLD_MS) {
        rafId = requestAnimationFrame(tickRing);
      }
    };

    btn.addEventListener("pointerdown", (ev) => {
      if (ev.button !== 0 && ev.pointerType === "mouse") return;
      activePointerId = ev.pointerId;
      holdStartMs = performance.now();
      suppressNextClick = true;
      btn.classList.add("holding");
      if (typeof btn.setPointerCapture === "function") {
        try {
          btn.setPointerCapture(ev.pointerId);
        } catch {
          // Ignore synthetic pointer events without active capture.
        }
      }
      rafId = requestAnimationFrame(tickRing);
    });

    btn.addEventListener("pointerup", (ev) => {
      if (activePointerId !== ev.pointerId) return;
      const holdMs = Math.min(MAX_HOLD_MS, Math.max(1, Math.round(performance.now() - holdStartMs)));
      resetRing();
      onTrigger(actionName, true, holdMs);
    });

    btn.addEventListener("pointercancel", () => {
      suppressNextClick = false;
      resetRing();
    });

    // Keyboard accessibility (Enter / Space without pointerdown)
    btn.addEventListener("click", () => {
      if (suppressNextClick) {
        suppressNextClick = false;
        return;
      }
      onTrigger(actionName, true, 150);
    });
  } else {
    const textEl = document.createElement("span");
    textEl.className = "action-btn-label";
    textEl.textContent = label;
    btn.appendChild(textEl);
    btn.addEventListener("click", () => {
      onTrigger(actionName, false, null);
    });
  }

  return btn;
}
export const ActionButton = createActionButton;

export function applyWidgetSnapshot(el, resolved) {
  if (!el || !resolved) return;
  const widgetType = el.dataset.widget;
  const valEl = el.querySelector(".widget-value");

  setAlertDataset(el, resolved);

  if (widgetType === "number-card") {
    if (valEl) {
      valEl.textContent = resolved.displayText;
      valEl.className = `kv-val widget-value${resolved.isPlaceholder ? " placeholder" : resolved.isAvailable ? "" : " na"}`;
    }
    return;
  }

  if (widgetType === "bar-gauge") {
    if (valEl) {
      valEl.textContent = resolved.displayText;
      valEl.className = `kv-val widget-value${resolved.isAvailable ? "" : " na"}`;
    }
    const fillEl = el.querySelector(".bar-fill");
    if (fillEl) {
      const pct = resolved.ratio !== null ? Math.round(resolved.ratio * 1000) / 10 : 0;
      fillEl.style.width = `${pct}%`;
      fillEl.dataset.alert = resolved.isAvailable ? resolved.alertState : "off";
    }
    return;
  }

  if (widgetType === "status-badge") {
    if (valEl) {
      valEl.textContent = resolved.displayText;
      const stateClass = !resolved.isAvailable
        ? "na"
        : resolved.isActive
          ? "pill-active"
          : "pill-standby";
      valEl.className = `status-pill widget-value ${stateClass}`;
    }
    return;
  }

  if (widgetType === "annunciator-pill") {
    const clsMap = {
      nominal: "ann-nominal",
      caution: "ann-caution",
      warning: "ann-warning",
      danger: "ann-danger",
      critical: "ann-critical",
      off: "ann-off"
    };
    const nextCls = resolved.isAvailable ? (clsMap[resolved.alertState] || "ann-off") : "ann-off";
    el.className = `widget widget-annunciator-pill ${nextCls}`;
    if (valEl) {
      valEl.textContent = resolved.isAvailable ? resolved.displayText : "OFF";
    }
  }
}

export function patchTelemetryWidgets(container, frame, catalogMap, options = {}) {
  if (!container) return { patchedFast: 0, patchedSlow: 0 };
  const updateFast = options.updateFast !== false;
  const updateSlow = Boolean(options.updateSlow);
  const overrideSpecs = options.overrideSpecs || null;

  const widgets = container.querySelectorAll("[data-field-id]");
  let patchedFast = 0;
  let patchedSlow = 0;

  for (const el of widgets) {
    const fieldId = el.dataset.fieldId;
    const isDomPlaceholder = el.dataset.widgetKind === "placeholder";
    const specOverride = isDomPlaceholder
      ? { kind: "placeholder", placeholderText: el.dataset.placeholderText || "PLACEHOLDER", ...(overrideSpecs?.[fieldId] || {}) }
      : (overrideSpecs ? overrideSpecs[fieldId] : null);
    const resolved = resolveFieldValue(fieldId, frame, catalogMap, specOverride);
    const tier = el.dataset.cadence || resolved.tier || "fast";

    if (tier === "slow") {
      if (!updateSlow) continue;
      applyWidgetSnapshot(el, resolved);
      patchedSlow++;
    } else {
      if (!updateFast) continue;
      applyWidgetSnapshot(el, resolved);
      patchedFast++;
    }
  }

  return { patchedFast, patchedSlow };
}

export function createTieredPatcher(slowIntervalMs = SLOW_PATCH_INTERVAL_MS) {
  let lastSlowAt = 0;
  return {
    patch(container, frame, catalogMap, options = {}) {
      const now = typeof options.now === "number" ? options.now : performance.now();
      const forceSlow = Boolean(options.forceSlow);
      const dueForSlow = forceSlow || lastSlowAt === 0 || (now - lastSlowAt) >= slowIntervalMs;
      const result = patchTelemetryWidgets(container, frame, catalogMap, {
        ...options,
        updateFast: true,
        updateSlow: dueForSlow
      });
      if (dueForSlow && result.patchedSlow > 0) {
        lastSlowAt = now;
      }
      return result;
    },
    resetSlowTimer() {
      lastSlowAt = 0;
    }
  };
}

export function renderActionDeck(actionsHost, deps) {
  if (!actionsHost) return;
  const canTrigger = Boolean(deps && (deps.canTriggerActions ?? deps.isDesktop));
  if (!canTrigger) {
    actionsHost.innerHTML = "";
    delete actionsHost.dataset.actionsKey;
    return;
  }

  const actions = Array.isArray(deps.actions) ? deps.actions : [];
  const actionsKey = JSON.stringify([deps.actionsStatus || "", actions.map((a) => [a.actionName, a.holdable])]);
  if (actionsHost.dataset.actionsKey === actionsKey) {
    return;
  }

  actionsHost.dataset.actionsKey = actionsKey;
  actionsHost.innerHTML = "";

  const card = document.createElement("div");
  card.className = "card";
  if (deps.actionWidgetId) {
    card.dataset.widgetId = deps.actionWidgetId;
    card.dataset.widgetLabel = "Desktop Actions";
    card.dataset.defaultSize = "L";
  }

  const title = document.createElement("h2");
  title.className = "card-title";
  title.textContent = "Desktop Actions (Dynamic §4 List)";

  const row = document.createElement("div");
  row.className = "action-row";

  const refreshBtn = document.createElement("button");
  refreshBtn.type = "button";
  refreshBtn.className = "btn btn-secondary";
  refreshBtn.textContent = "Refresh Actions";
  refreshBtn.addEventListener("click", () => deps.onRefreshActions?.());
  row.appendChild(refreshBtn);

  const grid = document.createElement("div");
  grid.className = "actions-grid";

  if (actions.length > 0) {
    for (const action of actions) {
      grid.appendChild(createActionButton(action, deps.onTriggerAction));
    }
  } else {
    const hint = document.createElement("span");
    hint.className = "hint";
    hint.textContent = deps.actionsStatus || "No live actions cached. Connect to Star Citizen and click Refresh Actions.";
    grid.appendChild(hint);
  }

  card.append(title, row, grid);
  actionsHost.appendChild(card);
}

function classifyFaceAlert(val) {
  if (val === null || val === undefined || Number.isNaN(val)) return "off";
  if (val <= 0.15) return "critical";
  if (val <= 0.35) return "danger";
  if (val <= 0.6) return "warning";
  return "nominal";
}

function setArcState(arcEl, value) {
  if (!arcEl) return;
  if (value === null || value === undefined) {
    arcEl.classList.add("shield-arc-hidden");
    arcEl.dataset.alert = "off";
    return;
  }
  arcEl.classList.remove("shield-arc-hidden");
  arcEl.dataset.alert = classifyFaceAlert(value);
  arcEl.style.opacity = String(0.32 + Math.max(0, Math.min(1, value)) * 0.68);
}

export function createShieldArcsWidget() {
  const box = document.createElement("div");
  box.className = "shield-arcs-box";
  box.dataset.cadence = "fast";
  box.innerHTML = `
    <div class="shield-arcs-head">
      <span class="kv-key">Shield Arcs (FLT-04)</span>
      <span class="shield-meta"><strong class="shield-topo">N/A</strong> · <span class="shield-total na">N/A</span></span>
    </div>
    <div class="shield-svg-wrap">
      <svg class="shield-svg" viewBox="0 0 140 140" aria-label="Ship Shield Arcs">
        <polygon class="shield-hull-icon" points="70,42 86,88 70,79 54,88"></polygon>
        <circle class="shield-arc shield-bubble shield-arc-hidden" cx="70" cy="70" r="54"></circle>
        <path class="shield-arc shield-dual-front shield-arc-hidden" d="M 22 66 A 50 50 0 0 1 118 66"></path>
        <path class="shield-arc shield-dual-rear shield-arc-hidden" d="M 118 74 A 50 50 0 0 1 22 74"></path>
        <path class="shield-arc shield-quad-front shield-arc-hidden" d="M 38 30 A 50 50 0 0 1 102 30"></path>
        <path class="shield-arc shield-quad-right shield-arc-hidden" d="M 110 38 A 50 50 0 0 1 110 102"></path>
        <path class="shield-arc shield-quad-rear shield-arc-hidden" d="M 102 110 A 50 50 0 0 1 38 110"></path>
        <path class="shield-arc shield-quad-left shield-arc-hidden" d="M 30 102 A 50 50 0 0 1 30 38"></path>
      </svg>
      <div class="shield-faces-readout">
        <span class="shield-face-line" data-face="0">F: N/A</span>
        <span class="shield-face-line" data-face="1">A: N/A</span>
        <span class="shield-face-line" data-face="2">P: N/A</span>
        <span class="shield-face-line" data-face="3">S: N/A</span>
      </div>
    </div>`;
  return box;
}

export function patchShieldArcs(box, frame) {
  if (!box) return;
  const f = frame?.flight || null;
  const faces = Array.isArray(f?.shieldFaces) ? f.shieldFaces : null;
  const overall = typeof f?.shieldLevel === "number" ? f.shieldLevel : null;

  const topoEl = box.querySelector(".shield-topo");
  const totalEl = box.querySelector(".shield-total");
  const bubble = box.querySelector(".shield-bubble");
  const dFront = box.querySelector(".shield-dual-front");
  const dRear = box.querySelector(".shield-dual-rear");
  const qFront = box.querySelector(".shield-quad-front");
  const qRight = box.querySelector(".shield-quad-right");
  const qRear = box.querySelector(".shield-quad-rear");
  const qLeft = box.querySelector(".shield-quad-left");

  if (totalEl) {
    totalEl.textContent = overall !== null ? `${Math.round(overall * 100)}%` : "N/A";
    totalEl.className = `shield-total${overall !== null ? "" : " na"}`;
  }

  [bubble, dFront, dRear, qFront, qRight, qRear, qLeft].forEach((el) => setArcState(el, null));

  const faceLines = box.querySelectorAll(".shield-face-line");
  if (!faces || faces.length === 0) {
    if (topoEl) topoEl.textContent = overall !== null ? "1-FACE" : "N/A";
    if (overall !== null) setArcState(bubble, overall);
    faceLines.forEach((line, i) => {
      line.classList.toggle("hidden", i > 0);
      line.textContent = i === 0 ? `ALL: ${overall !== null ? `${Math.round(overall * 100)}%` : "N/A"}` : "";
    });
    return;
  }

  if (faces.length === 1) {
    if (topoEl) topoEl.textContent = "BUBBLE";
    setArcState(bubble, faces[0]);
    faceLines.forEach((line, i) => {
      line.classList.toggle("hidden", i > 0);
      if (i === 0) line.textContent = `ALL: ${Math.round(faces[0] * 100)}%`;
    });
  } else if (faces.length === 2) {
    if (topoEl) topoEl.textContent = "DUAL";
    setArcState(dFront, faces[0]);
    setArcState(dRear, faces[1]);
    const labels = ["FWD", "AFT"];
    faceLines.forEach((line, i) => {
      line.classList.toggle("hidden", i >= 2);
      if (i < 2) line.textContent = `${labels[i]}: ${Math.round(faces[i] * 100)}%`;
    });
  } else {
    if (topoEl) topoEl.textContent = "QUAD";
    setArcState(qFront, faces[0]);
    setArcState(qRear, faces[1]);
    setArcState(qLeft, faces[2]);
    setArcState(qRight, faces[3]);
    const labels = ["FWD", "AFT", "PORT", "STBD"];
    faceLines.forEach((line, i) => {
      line.classList.remove("hidden");
      line.textContent = `${labels[i]}: ${Math.round((faces[i] ?? 0) * 100)}%`;
    });
  }
}

export function patchWeaponList(listEl, frame) {
  if (!listEl) return;
  const weapons = Array.isArray(frame?.weapons?.weapons) ? frame.weapons.weapons : null;

  if (!weapons || weapons.length === 0) {
    if (listEl.dataset.weaponSig !== "empty") {
      listEl.dataset.weaponSig = "empty";
      listEl.innerHTML = `<span class="hint">No ship weapons reported in current TelemetryFrame.</span>`;
    }
    return;
  }

  const sig = weapons.map((w) => w.name).join("|");
  if (listEl.dataset.weaponSig !== sig) {
    listEl.dataset.weaponSig = sig;
    listEl.innerHTML = "";
    weapons.forEach((w, idx) => {
      const row = document.createElement("div");
      row.className = "weapon-row";
      row.dataset.weaponIdx = String(idx);
      row.innerHTML = `
        <span class="weapon-name">${escapeHtml(w.name)}</span>
        <span class="weapon-pills">
          <span class="status-pill wpn-pwr">PWR</span>
          <span class="status-pill wpn-rdy">RDY</span>
          <span class="status-pill wpn-grp">GRP</span>
        </span>`;
      listEl.appendChild(row);
    });
  }

  const rows = listEl.querySelectorAll(".weapon-row");
  weapons.forEach((w, idx) => {
    const row = rows[idx];
    if (!row) return;
    const pwr = row.querySelector(".wpn-pwr");
    const rdy = row.querySelector(".wpn-rdy");
    const grp = row.querySelector(".wpn-grp");
    if (pwr) {
      pwr.textContent = w.isPowered ? "PWR" : "OFF";
      pwr.className = `status-pill wpn-pwr ${w.isPowered ? "pill-active" : "pill-standby"}`;
    }
    if (rdy) {
      rdy.textContent = w.readyToFire ? "RDY" : "WAIT";
      rdy.className = `status-pill wpn-rdy ${w.readyToFire ? "pill-active" : "pill-standby"}`;
    }
    if (grp) {
      grp.textContent = w.containedInPreset ? "GRP" : "---";
      grp.className = `status-pill wpn-grp ${w.containedInPreset ? "pill-active" : "pill-standby"}`;
    }
  });
}

export function renderDynamicControlStrip(host, controlSpecs, deps) {
  if (!host) return;
  const actions = Array.isArray(deps?.actions) ? deps.actions : [];
  const actionMap = new Map(actions.map((a) => [a.actionName, a]));
  const canTrigger = Boolean(deps && (deps.canTriggerActions ?? deps.isDesktop));
  const key = JSON.stringify([
    canTrigger,
    controlSpecs.map((c) => [c.actionName, actionMap.has(c.actionName), Boolean(actionMap.get(c.actionName)?.holdable)])
  ]);

  if (host.dataset.controlKey === key) return;
  host.dataset.controlKey = key;
  host.innerHTML = "";

  if (!canTrigger) {
    const note = document.createElement("span");
    note.className = "hint";
    note.textContent = "LAN Read-Only mode: pair with 6-digit PIN to unlock interactive cockpit controls.";
    host.appendChild(note);
    return;
  }

  if (typeof deps?.onRefreshActions === "function") {
    const refreshBtn = document.createElement("button");
    refreshBtn.type = "button";
    refreshBtn.className = "btn btn-secondary";
    refreshBtn.textContent = "Refresh Actions";
    refreshBtn.addEventListener("click", () => deps.onRefreshActions());
    host.appendChild(refreshBtn);
  }

  for (const spec of controlSpecs) {
    const liveAction = actionMap.get(spec.actionName);
    if (liveAction) {
      host.appendChild(
        createActionButton({ actionName: liveAction.actionName, label: spec.label, holdable: liveAction.holdable }, deps.onTriggerAction)
      );
    } else {
      const disabledBtn = document.createElement("button");
      disabledBtn.type = "button";
      disabledBtn.className = "action-btn action-btn-unavailable";
      disabledBtn.disabled = true;
      disabledBtn.title = `Action '${spec.actionName}' not in cached Star Citizen action list`;
      disabledBtn.textContent = spec.label;
      host.appendChild(disabledBtn);
    }
  }
}
