"use strict";

const icons = {
    brand: "M12 2 21 7v10l-9 5-9-5V7z M12 2v20 M3 7l9 5 9-5 M3 17l9-5 9 5",
    person: "M9 7a3 3 0 1 1 6 0 3 3 0 0 1-6 0Z M5 20v-2a7 5 0 0 1 14 0v2Z",
    group: "M9 9a3 3 0 1 1 6 0 3 3 0 0 1-6 0Z M5 20v-2a7 5 0 0 1 14 0v2Z M6 6a2 2 0 1 0 0 4 M18 6a2 2 0 1 1 0 4 M4 13c-2 0-3 2-3 4v2 M20 13c2 0 3 2 3 4v2",
    army: "M3 8h7V3H3z M14 8h7V3h-7z M3 21h7v-5H3z M14 21h7v-5h-7z M12 8v8 M7 12h10",
    sliders: "M4 6h6m4 0h6M4 12h10m4 0h2M4 18h2m4 0h10 M10 4v4 M14 10v4 M6 16v4",
    fullscreen: "M9 4H4v5m11-5h5v5M4 15v5h5m11-5v5h-5",
    pin: "M12 21s6-6 6-12A6 6 0 0 0 6 9c0 6 6 12 6 12Z M10 9a2 2 0 1 0 4 0 2 2 0 0 0-4 0Z",
    diamond: "m12 3 9 9-9 9-9-9z m0 6 3 3-3 3-3-3z",
    map: "m3 6 6-3 6 3 6-3v15l-6 3-6-3-6 3z M9 3v15m6-12v15",
    target: "M12 3v4m0 10v4M3 12h4m10 0h4 M5 12a7 7 0 1 0 14 0 7 7 0 0 0-14 0Z M11 12h2",
    north: "m12 3 6 16-6-4-6 4z",
    flag: "M5 22V3m0 1c6-4 8 4 15 0v11c-7 4-9-4-15 0",
    close: "m6 6 12 12M18 6 6 18",
    image: "M3 4h18v16H3z m0 12 5-5 5 5 3-4 5 5 M15 8h2",
    keyboard: "M2 6h20v12H2z M5 10h1m3 0h1m3 0h1m3 0h1M5 14h1m3 0h6m2 0h1",
    move: "M12 2v20M2 12h20m-7-7-3-3-3 3m6 14-3 3-3-3M5 9l-3 3 3 3m14-6 3 3-3 3",
    stand: "M9 4a2 2 0 1 0 4 0 2 2 0 0 0-4 0Z M11 7v7l-4 7m4-7 4 7m-4-12 5 3 3-1M11 9l-6 4",
    crouch: "M15 5a2 2 0 1 0 4 0 2 2 0 0 0-4 0Z M15 8l-6 3-2 4 5 2-4 3H4m11-12 3 4h3m-9 5 4-2 2 5h3",
    prone: "M17 11a2 2 0 1 0 4 0 2 2 0 0 0-4 0Z M3 16h6l6-3 3 4h4m-13-1 4-2m-11 5h20",
    distract: "m3 10 5 1-4 4 5 5 8-8-6-6-2 2V3m7 4 4-4m-1 8 3-1",
    search: "M4 10a6 6 0 1 0 12 0 6 6 0 0 0-12 0Z M14 14l6 6M8 10h4m-2-2v4",
    aggressive: "M5 19 19 5m-6 0h6v6M4 13l7 7m-7 0 3-3",
    defensive: "M12 3 4 6v5c0 5 4 8 8 10 4-2 8-5 8-10V6z m-3 9 2 2 4-4",
    hold: "M8 4h8l4 4v8l-4 4H8l-4-4V8z M9 9l6 6m0-6-6 6",
    eye: "M2 12s4-6 10-6 10 6 10 6-4 6-10 6-10-6-10-6Z M9 12a3 3 0 1 0 6 0 3 3 0 0 0-6 0Z",
    sound: "M3 10h4l4-4v12l-4-4H3z M14 9c2 1 2 5 0 6m3-8c4 2 4 8 0 10",
    plus: "M12 5v14M5 12h14",
    house: "m3 11 9-7 9 7M5 10v10h14V10m-9 10v-6h4v6",
    repair: "m8 13-5 5 3 3 5-5m-3-3a6 6 0 0 1 7-9l-3 4 4 4 4-3a6 6 0 0 1-9 7z",
    check: "m5 12 5 5 9-9",
    styles: "m12 3 9 5-9 5-9-5z M3 12l9 5 9-5M3 16l9 5 9-5",
    chevron: "m6 9 6 6 6-6",
    radio: "M5 8h14v13H5z M9 8V3m-1 9h8m-8 4h1m3 0h4",
    corners: "M3 11v9h7m11-9v9h-7M3 4h18"
};

const scenarios = {
    solo: {
        sector: "North bank · D4", title: "The Safehouse", objective: "Search the ground floor",
        threat: "Undetected", cash: 80, holdings: 0, contact: [.57, .31],
        units: [{ name: "Scout", role: "Solo survivor", health: 100, position: [.44, .491], count: 1 }]
    },
    squad: {
        sector: "North bank · D4", title: "Courtyard Sweep", objective: "Clear the north-bank approach",
        threat: "Patrol nearby", cash: 180, holdings: 1, contact: [.66, .35],
        units: [
            { name: "Scout", role: "Recon", health: 100, position: [.44, .491], count: 1 },
            { name: "Vega", role: "Assault", health: 78, position: [.39, .595], count: 1 },
            { name: "Leone", role: "Medical", health: 92, position: [.35, .625], count: 1 },
            { name: "Mara", role: "Engineering", health: 84, position: [.32, .654], count: 1 }
        ]
    },
    army: {
        sector: "North bank · D4", title: "North Bank", objective: "Secure the canal district",
        threat: "Contact reported", cash: 420, holdings: 7, contact: [.68, .39],
        units: [
            { name: "Alpha", role: "Line infantry", health: 96, position: [.43, .49], count: 32 },
            { name: "Bravo", role: "Line infantry", health: 84, position: [.4, .58], count: 32 },
            { name: "Charlie", role: "Recon", health: 79, position: [.35, .62], count: 32 },
            { name: "Delta", role: "Support", health: 93, position: [.56, .39], count: 32 },
            { name: "Echo", role: "Engineering", health: 100, position: [.62, .39], count: 32 },
            { name: "Foxtrot", role: "Reserve", health: 97, position: [.48, .4], count: 32 }
        ]
    }
};

const commandDefinitions = {
    move: ["Move", "M"], stand: ["Stand", "Q"], crouch: ["Crouch", "W"],
    prone: ["Prone", "E"], distract: ["Distract", "F"], search: ["Search", "R"],
    aggressive: ["Engage", "Z"], defensive: ["Defend", "X"], hold: ["Hold fire", "C"]
};
const postures = { stand: ["Standing", 12], crouch: ["Crouched", 4], prone: ["Prone", 1] };
const stances = { aggressive: "Aggressive", defensive: "Defensive", hold: "Hold fire" };
const palettes = {
    graphite: ["28 31 27", "#eeebe0", "#a9ada2"],
    slate: ["23 35 40", "#edf3f1", "#abc2c6"],
    clay: ["44 30 25", "#f7e9dd", "#cab2a5"]
};
const fonts = {
    system: '"Segoe UI", Arial, sans-serif',
    condensed: '"Bahnschrift SemiCondensed", "Arial Narrow", sans-serif',
    mono: '"Cascadia Mono", Consolas, monospace'
};
const capacity = 200;
const searchDuration = 2400;
const defaultBackdrop = "assets/safehouse.png";

const find = (selector) => document.querySelector(selector);
const scene = find("#scene");
const selection = find("#selection");
const overlays = find("#world-overlays");
const operations = find("#operations");
const settings = find("#settings");
const controls = find("#design-controls");
const directionPicker = find("#style-directions");
const directionToggle = find(".direction-toggle");
const shortcuts = find("#shortcuts");
const backdrop = find("#backdrop");
const minimap = find("#map-image");
const field = find("#field");
const toast = find("#toast");
const sessions = new Map();
let scenario;
let session;
let activeOperations;
let toastTimer;
let customBackdrop;
let searchTimer;
let direction;

function icon(name)
{
    return `<span data-icon="${name}" aria-hidden="true">${drawIcon(name)}</span>`;
}

function drawIcon(name)
{
    return `<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.55" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true"><path d="${icons[name]}"/></svg>`;
}

function renderView(element, markup)
{
    const focus = element.contains(document.activeElement) ? document.activeElement.dataset.focus : null;
    element.innerHTML = markup;
    if (focus)
    {
        element.querySelector(`[data-focus="${focus}"]`)?.focus({ preventScroll: true });
    }
}

function makeSession(data)
{
    const units = structuredClone(data.units);
    units.filter(unit => unit.count > 1).forEach(unit => {
        unit.lead = { position: clampPoint([unit.position[0] + .015, unit.position[1] + .012]) };
    });
    return {
        units, current: null, posture: "crouch", stance: "hold",
        mapCursor: [...data.units[0].position], cash: data.cash, holdings: data.holdings,
        reserve: 0, targeting: null, pending: null, search: 0, inspecting: false,
        site: "safehouse",
        sites: Object.fromEntries(Object.keys(siteCatalog).map(id => [id, { claimed: false, repaired: false }]))
    };
}

function switchScenario(name)
{
    cancelTargeting();
    scenario = name;
    scene.dataset.scenario = name;
    if (!sessions.has(name))
    {
        sessions.set(name, makeSession(scenarios[name]));
    }
    session = sessions.get(name);
    toast.hidden = true;
    document.querySelectorAll("[data-scenario]").forEach(button => {
        button.setAttribute("aria-pressed", String(button.dataset.scenario === name));
    });
    render();
}

function summary()
{
    const count = session.units.reduce((total, unit) => total + unit.count, session.reserve);
    const unit = session.units[session.current];
    if (!unit && scenario !== "solo")
    {
        return {
            name: scenario === "army" ? "North Bank Company" : "Recon Section",
            role: scenario === "army" ? `${session.units.length} groups · ${count} soldiers` : `${count} soldiers selected`,
            health: Math.round(session.units.reduce((sum, member) => sum + member.health, 0) / session.units.length),
            count
        };
    }
    const member = unit ?? session.units[0];
    if (session.inspecting)
    {
        return { ...member, name: `${member.name} squad lead`, role: member.role, count: 1 };
    }
    return { ...member, role: member.count === 1 ? member.role : `${member.role} · ${member.count} soldiers` };
}

function availableCommands(count)
{
    if (count > 1)
    {
        return ["move", "aggressive", "defensive", "hold"];
    }
    const commands = ["move", "stand", "crouch", "prone", "distract"];
    return scenario === "solo" ? [...commands, "search"] : commands;
}

function commandButton(name)
{
    const [label, key] = commandDefinitions[name];
    const isAvailable = Object.hasOwn(stances, name) || availableCommands(summary().count).includes(name);
    const isSearchUnavailable = name === "search" && (session.search !== 0 || !isInSearchRoom());
    const disabled = !isAvailable || isSearchUnavailable;
    const selected = !disabled && [session.posture, session.stance, session.targeting].includes(name);
    return `<button type="button" class="command" data-command="${name}" data-focus="${name}" aria-pressed="${selected}" aria-keyshortcuts="${key}" ${disabled ? "disabled" : ""}>${icon(name)}<span>${label}</span><kbd>${key}</kbd></button>`;
}

function renderSelection()
{
    const info = summary();
    if (concept !== "classic")
    {
        renderView(selection, renderConceptSelection(info, availableCommands(info.count)));
        renderConceptRoster();
        positionFieldOrders();
        return;
    }
    const [posture, noise] = postures[session.posture];
    const roster = scenario === "solo" ? "" : `<div class="roster" aria-label="Select units">
        <button type="button" data-unit="all" data-focus="unit-all" aria-pressed="${session.current === null}">All</button>
        ${session.units.map((unit, index) => `<button type="button" data-unit="${index}" data-focus="unit-${index}" aria-pressed="${session.current === index}" aria-keyshortcuts="${index + 1}">${icon(unit.count > 1 ? "army" : "person")}${unit.name}<kbd>${index + 1}</kbd></button>`).join("")}</div>`;
    const inspect = scenario === "army" && session.current !== null
        ? `<button type="button" data-inspect data-focus="inspect">${session.inspecting ? "Select group" : "Inspect squad lead"}</button>`
        : "";
    renderView(selection, `<div class="selection-header">
        <span class="unit-symbol" data-icon="${info.count === 1 ? "person" : "group"}">${drawIcon(info.count === 1 ? "person" : "group")}</span>
        <div class="selection-title"><h2>${info.name}</h2><p>${info.role}</p></div>
        <div class="condition"><span>Condition <strong>${info.health}%</strong></span><span class="condition-track" aria-hidden="true"><i style="width:${info.health}%"></i></span></div>
      </div>${roster}<div class="commands" aria-label="Commands">${availableCommands(info.count).map(commandButton).join("")}</div>
      <div class="selection-footer"><span>${icon(info.count === 1 ? "sound" : "defensive")}${info.count === 1 ? `Footsteps <strong>${noise} m</strong>` : `Stance <strong>${stances[session.stance]}</strong>`}</span>
      ${info.count === 1 ? `<span>${posture} · ${stances[session.stance]}</span>` : ""}${inspect}</div>`);
}

function renderWorld()
{
    const data = scenarios[scenario];
    const units = session.units.map((unit, index) => {
        const selected = session.current === null || (session.current === index && !session.inspecting);
        const marker = `type="button" class="world-unit ${selected ? "is-selected" : ""}" data-world-unit="${index}" data-focus="world-unit-${index}" aria-label="Select ${unit.name}" aria-pressed="${selected}" style="${positionStyle(unit.position)}"`;
        if (scenario === "solo" && unit.position.every((coordinate, axis) => coordinate === data.units[0].position[axis]))
        {
            return `<button ${marker}><i class="noise-ring" style="--noise-scale:${postures[session.posture][1] / 8 + .5}"></i></button>`;
        }
        return `<button ${marker}><span class="world-health"><i style="width:${unit.health}%"></i></span></button>`;
    }).join("");
    const lead = session.inspecting
        ? `<span class="world-unit is-selected" style="${positionStyle(focusedUnit().position)}"><i class="noise-ring"></i></span>`
        : "";
    const room = scenario === "solo" && (isInSearchRoom() || session.search > 0) ? roomMarker() : "";
    const contact = scenario !== "solo" || session.pending?.kind === "distract"
        ? `<span class="world-contact" style="${positionStyle(data.contact)}">${icon("eye")}${session.pending?.kind === "distract" ? "Investigating" : "Patrol"}</span>`
        : "";
    const order = session.pending ? `<span class="world-order" style="${positionStyle(session.pending.position)}">${icon(session.pending.kind)}</span>` : "";
    renderView(overlays, units + lead + room + contact + order + cornerSiteMarker());
}

function positionStyle([x, y])
{
    return `left:${x * 100}%;top:${y * 100}%`;
}

function roomMarker()
{
    const label = session.search >= searchDuration ? "Room searched" : session.search > 0 ? `Searching · ${Math.min(99, Math.round(session.search / searchDuration * 100))}%` : "Search room";
    return `<button type="button" class="world-action" style="left:52%;top:54%" data-command="search" data-focus="room" ${session.search ? "disabled" : ""}>${icon(session.search >= searchDuration ? "check" : "search")}<span>${label}</span>${session.search ? "" : "<kbd>R</kbd>"}</button>`;
}

function renderMap()
{
    const units = session.inspecting ? [...session.units, focusedUnit()] : session.units;
    drawMinimap(minimap, {
        units, contact: scenarios[scenario].contact, cursor: session.mapCursor,
        selection: session.inspecting ? units.length - 1 : scenario === "solo" ? 0 : session.current
    }, direction.dataset.direction);
    const [x, y] = session.mapCursor;
    find("#map-grid").textContent = String.fromCharCode(65 + Math.min(7, Math.floor(x * 8))) + Math.min(8, 1 + Math.floor(y * 8));
}

function renderOperations()
{
    const balance = `<p class="balance">Cash <strong>$${session.cash}</strong></p>`;
    const armyCount = session.units.reduce((count, unit) => count + unit.count, session.reserve);
    const forces = balance + `<p>${armyCount} / ${capacity} soldiers</p>
        ${offer("recruit", "plus", "Recruit soldier", "$40", armyCount < capacity && session.cash >= 40)}
        ${offer("specialist", "person", "Recruit specialist", "$90", armyCount < capacity && session.cash >= 90)}`;
    const site = currentSite();
    const name = site.name === "Safehouse" ? "safehouse" : site.name;
    const territory = balance + `<p>${concept === "district" ? site.use : `${session.holdings} holdings`} · ${siteStatus(site)}</p>
        ${offer("claim", "flag", site.claimed ? `${site.name} claimed` : `Claim ${name}`, `$${site.cost}`, !site.claimed && session.cash >= site.cost)}
        ${offer("repair", "repair", site.repaired ? "Fortification complete" : `Fortify ${name}`, "$60", site.claimed && !site.repaired && session.cash >= 60)}`;
    operations.hidden = !activeOperations;
    if (activeOperations)
    {
        const title = activeOperations === "forces" ? "Forces" : concept === "district" || concept === "corners" ? site.name : "Territory";
        renderView(operations, `<div class="panel-heading"><h2 id="operations-title">${icon(activeOperations === "forces" ? "army" : "flag")}${title}</h2>
        <button type="button" class="icon-button" data-panel="${activeOperations}" aria-label="Close operations">${icon("close")}</button></div><div class="flyout-content">${activeOperations === "forces" ? forces : territory}</div>`);
    }
    document.querySelectorAll(".operations-buttons button").forEach(button => {
        button.setAttribute("aria-expanded", String(button.dataset.panel === activeOperations));
    });
    updateRadio();
    renderPropertyMarkers();
    const landmark = find(".corner-site");
    if (landmark)
    {
        landmark.setAttribute("aria-expanded", String(activeOperations === "territory"));
    }
}

function offer(action, symbol, label, price, enabled)
{
    return `<button type="button" class="offer" data-action="${action}" data-focus="${action}" ${enabled ? "" : "disabled"}>${icon(symbol)}${label}<strong>${price}</strong></button>`;
}

function render()
{
    const data = scenarios[scenario];
    find("#sector").textContent = data.sector;
    find("#mission-title").textContent = data.title;
    find("#objective").textContent = scenario === "solo" && session.search >= searchDuration ? "Ground floor searched" : data.objective;
    const threat = find("#threat");
    const distracted = session.pending?.kind === "distract";
    threat.dataset.alert = String(scenario !== "solo" || distracted);
    threat.innerHTML = `<span class="threat-icon" data-icon="eye">${drawIcon("eye")}</span><div><span class="eyebrow">Local threat</span><strong>${distracted ? "Investigating noise" : data.threat}</strong></div>`;
    find("#simulation-status").textContent = session.targeting ? "Choose a destination · Esc to cancel" : "Right-click the field to move";
    scene.toggleAttribute("data-targeting", Boolean(session.targeting));
    renderSelection();
    renderWorld();
    renderMap();
    renderOperations();
}

function notify(message)
{
    clearTimeout(toastTimer);
    toast.textContent = message;
    toast.hidden = false;
    toastTimer = setTimeout(() => { toast.hidden = true; }, 2450);
}

function cancelTargeting()
{
    if (session)
    {
        session.targeting = null;
    }
}

function focusUnit(index)
{
    session.current = index === "all" ? null : Number(index);
    session.inspecting = false;
    session.mapCursor = session.units[session.current ?? 0].position;
    cancelTargeting();
    render();
}

function focusedUnit()
{
    const unit = session.units[session.current ?? 0];
    return session.inspecting ? unit.lead : unit;
}

function isInSearchRoom()
{
    const [x, y] = session.units[0].position;
    return x >= .41 && x <= .62 && y >= .435 && y <= .57;
}

function executeCommand(name)
{
    if (name in stances)
    {
        session.stance = name;
        render();
        return;
    }
    if (!availableCommands(summary().count).includes(name))
    {
        return;
    }
    if (name in postures)
    {
        session.posture = name;
        render();
        return;
    }
    if (name === "search")
    {
        beginSearch();
        return;
    }
    session.targeting = session.targeting === name ? null : name;
    render();
    if (session.targeting)
    {
        notify(name === "move" ? "Choose a destination" : "Choose where to make a noise");
    }
}

function beginSearch()
{
    const searchSession = session;
    if (searchSession.search > 0 || !isInSearchRoom())
    {
        return;
    }
    cancelTargeting();
    const start = performance.now();
    searchSession.search = 1;
    render();
    searchTimer = setInterval(() => {
        searchSession.search = Math.min(searchDuration, performance.now() - start);
        if (searchSession.search >= searchDuration)
        {
            clearInterval(searchTimer);
            searchSession.cash += 35;
            if (session === searchSession)
            {
                render();
                notify("Ground floor searched · $35 recovered");
            }
            return;
        }
        if (session === searchSession)
        {
            renderWorld();
        }
    }, 140);
}

function pointFromEvent(event, element)
{
    const rect = element.getBoundingClientRect();
    return clampPoint([(event.clientX - rect.left) / rect.width, (event.clientY - rect.top) / rect.height]);
}

function clampPoint(point)
{
    return point.map(value => Math.max(.02, Math.min(.98, value)));
}

function issueOrder(kind, position)
{
    session.pending = { kind, position };
    session.mapCursor = position;
    cancelTargeting();
    if (kind === "move")
    {
        const units = session.current !== null || scenario === "solo" ? [focusedUnit()] : session.units;
        units.forEach((unit, index) => {
            const destination = clampPoint([position[0] + index % 3 * .018, position[1] + Math.floor(index / 3) * .029]);
            if (unit.lead)
            {
                unit.lead.position = clampPoint(unit.lead.position.map((coordinate, axis) => coordinate + destination[axis] - unit.position[axis]));
            }
            unit.position = destination;
        });
    }
    render();
    notify(kind === "move" ? "Move order issued" : "Noise distraction placed");
}

function setOperations(panel)
{
    activeOperations = activeOperations === panel ? null : panel;
    if (concept === "field")
    {
        radioOpen = true;
    }
    renderOperations();
}

function purchase(action)
{
    const id = concept === "district" ? session.site : "safehouse";
    const site = session.sites[id];
    const costs = { recruit: 40, specialist: 90, claim: siteCatalog[id].cost, repair: 60 };
    const armyCount = session.units.reduce((count, unit) => count + unit.count, session.reserve);
    const allowed = {
        recruit: armyCount < capacity, specialist: armyCount < capacity,
        claim: !site.claimed, repair: site.claimed && !site.repaired
    };
    if (!allowed[action] || session.cash < costs[action])
    {
        return;
    }
    session.cash -= costs[action];
    if (action === "claim")
    {
        site.claimed = true;
        session.holdings += 1;
    }
    else if (action === "repair")
    {
        site.repaired = true;
    }
    else
    {
        session.reserve += 1;
    }
    render();
    notify({ recruit: "Soldier assigned to reserve", specialist: "Specialist assigned to reserve", claim: `${siteCatalog[id].name} claimed`, repair: `${siteCatalog[id].name} fortified` }[action]);
}

function togglePanel(panel)
{
    if (panel === "radio")
    {
        radioOpen = !radioOpen;
        if (!radioOpen)
        {
            activeOperations = null;
        }
        renderOperations();
        find(radioOpen ? "#radio-menu button" : ".radio-toggle").focus();
        return;
    }
    if (panel === "settings" || panel === "shortcuts")
    {
        const isSettings = panel === "settings";
        const opening = isSettings ? settings.hidden : !shortcuts.open;
        if (isSettings)
        {
            settings.hidden = !opening;
            (opening ? find(concept === "classic" ? "#layout" : "#palette") : find(".customize")).focus();
        }
        else if (opening)
        {
            shortcuts.showModal();
        }
        else
        {
            shortcuts.close();
        }
        find(`button[data-panel="${panel}"][aria-controls]`).setAttribute("aria-expanded", String(opening));
        return;
    }
    const focusWasInside = operations.contains(document.activeElement);
    setOperations(panel);
    if (focusWasInside && !activeOperations)
    {
        find(`.operations-buttons [data-panel="${panel}"]`).focus();
    }
}

function applyDesign()
{
    const data = new FormData(controls);
    const palette = palettes[data.get("palette")];
    const styles = document.documentElement.style;
    ["--surface", "--paper", "--muted"].forEach((property, index) => {
        styles.setProperty(property, palette?.[index] ?? "");
    });
    styles.setProperty("--accent", data.get("accent"));
    styles.setProperty("--typeface", fonts[data.get("font")] ?? "");
    styles.setProperty("--panel-opacity", Number(data.get("opacity")) / 100);
    styles.setProperty("--hud-gap", `${data.get("spacing")}px`);
    scene.dataset.layout = data.get("layout") === "direction" ? direction.dataset.layout : data.get("layout");
    overlays.hidden = !data.has("world");
    scene.toggleAttribute("data-world", data.has("world"));
    find("#opacity-value").textContent = `${data.get("opacity")}%`;
    find("#spacing-value").textContent = `${data.get("spacing")} px`;
}

function resetDesign()
{
    const root = document.documentElement;
    root.style.removeProperty("--accent");
    controls.elements.layout.value = "direction";
    controls.elements.palette.value = "direction";
    controls.elements.font.value = "direction";
    controls.elements.accent.value = getComputedStyle(root).getPropertyValue("--accent").trim();
    controls.elements.opacity.value = direction.dataset.opacity;
    controls.elements.spacing.value = direction.dataset.spacing;
    applyDesign();
}

function chooseDirection(option)
{
    direction = option;
    document.documentElement.dataset.direction = option.dataset.direction;
    const title = option.querySelector("strong").textContent;
    find("#direction-name").textContent = option.dataset.shortName ?? title;
    directionToggle.setAttribute("aria-label", `Art direction: ${title}`);
    directionPicker.querySelectorAll(".direction-option").forEach(button => {
        button.setAttribute("aria-pressed", String(button === option));
    });
    resetDesign();
    if (session)
    {
        renderMap();
    }
}

function setBackdrop(url)
{
    const prior = customBackdrop;
    customBackdrop = url;
    backdrop.src = url || defaultBackdrop;
    find("#restore-backdrop").hidden = !url;
    if (prior)
    {
        URL.revokeObjectURL(prior);
    }
}

document.querySelectorAll("[data-icon]").forEach(element => {
    element.innerHTML = drawIcon(element.dataset.icon);
});

document.addEventListener("click", event => {
    const button = event.target.closest("button");
    if (!button || button.disabled)
    {
        return;
    }
    if (button.classList.contains("direction-option"))
    {
        chooseDirection(button);
        directionPicker.hidePopover();
        directionToggle.focus();
        return;
    }
    const { scenario: name, command, unit, panel, action, inspect, conceptChoice, site, fieldOrders, worldUnit } = button.dataset;
    if (conceptChoice) { chooseConcept(conceptChoice); }
    if (site) { selectSite(site); }
    if (worldUnit !== undefined)
    {
        if (session.targeting)
        {
            issueOrder(session.targeting, session.units[worldUnit].position);
        }
        else
        {
            fieldOrdersOpen = true;
            focusUnit(worldUnit);
        }
    }
    if (fieldOrders !== undefined)
    {
        fieldOrdersOpen = !fieldOrdersOpen;
        renderSelection();
    }
    if (name) { switchScenario(name); }
    if (command) { executeCommand(command); }
    if (unit) { focusUnit(unit); }
    if (panel) { togglePanel(panel); }
    if (action) { purchase(action); }
    if (inspect !== undefined)
    {
        session.inspecting = !session.inspecting;
        session.mapCursor = focusedUnit().position;
        render();
    }
});

field.addEventListener("click", event => {
    if (session.targeting)
    {
        const position = event.detail === 0 ? session.mapCursor : pointFromEvent(event, find("#image-plane"));
        issueOrder(session.targeting, position);
    }
});
field.addEventListener("contextmenu", event => {
    event.preventDefault();
    issueOrder(session.targeting || "move", pointFromEvent(event, find("#image-plane")));
});
find("#map-target").addEventListener("click", event => {
    // Local offsets keep map coordinates correct when the compass rotates the frame.
    const target = event.currentTarget;
    const position = event.detail === 0 ? session.mapCursor
        : clampPoint([event.offsetX / target.clientWidth, event.offsetY / target.clientHeight]);
    if (session.targeting)
    {
        issueOrder(session.targeting, position);
        return;
    }
    session.mapCursor = position;
    renderMap();
    notify(`Map focus · ${find("#map-grid").textContent}`);
});
find("#recenter").addEventListener("click", () => {
    session.mapCursor = focusedUnit().position;
    renderMap();
    notify("Minimap centered on selection");
});
controls.addEventListener("input", applyDesign);
controls.addEventListener("reset", event => {
    event.preventDefault();
    controls.elements.world.checked = true;
    resetDesign();
});
find("#upload").addEventListener("change", event => {
    const file = event.target.files[0];
    if (file)
    {
        setBackdrop(URL.createObjectURL(file));
        event.target.value = "";
    }
});
find("#restore-backdrop").addEventListener("click", () => setBackdrop(null));
backdrop.addEventListener("load", () => {
    scene.style.setProperty("--image-ratio", backdrop.naturalWidth / backdrop.naturalHeight);
    positionFieldOrders();
});
backdrop.addEventListener("error", () => {
    if (customBackdrop)
    {
        setBackdrop(null);
        notify("That screenshot could not be opened");
    }
});
find("#fullscreen").addEventListener("click", async () => {
    try
    {
        if (document.fullscreenElement)
        {
            await document.exitFullscreen();
        }
        else
        {
            await document.documentElement.requestFullscreen();
        }
    }
    catch
    {
        notify("Fullscreen is unavailable in this browser");
    }
});
shortcuts.addEventListener("close", () => find(".footer button").setAttribute("aria-expanded", "false"));

document.addEventListener("keydown", event => {
    if (event.defaultPrevented || event.ctrlKey || event.altKey || event.metaKey || shortcuts.open)
    {
        return;
    }
    if (directionPicker.matches(":popover-open"))
    {
        return;
    }
    if (event.key === "Escape")
    {
        if (session.targeting)
        {
            cancelTargeting();
            toast.hidden = true;
            render();
        }
        else if (!settings.hidden)
        {
            togglePanel("settings");
        }
        else if (activeOperations)
        {
            togglePanel(activeOperations);
        }
        else if (concept === "field" && radioOpen)
        {
            togglePanel("radio");
        }
        return;
    }
    if (event.target instanceof Element && event.target.closest("input, select, textarea"))
    {
        return;
    }
    if (event.key === "?")
    {
        togglePanel("shortcuts");
        return;
    }
    if (event.key.toLowerCase() === "o" && !event.repeat)
    {
        const nextOperations = activeOperations === "forces" ? "territory" : activeOperations || "forces";
        togglePanel(concept === "field" ? "radio" : nextOperations);
        return;
    }
    const groupIndex = Number(event.key) - 1;
    if (scenario !== "solo" && /^[1-8]$/.test(event.key) && groupIndex < session.units.length)
    {
        focusUnit(groupIndex);
        return;
    }
    const command = Object.entries(commandDefinitions).find(([, [, key]]) => key.toLowerCase() === event.key.toLowerCase());
    if (command && !event.repeat)
    {
        executeCommand(command[0]);
    }
});

if (backdrop.complete && backdrop.naturalWidth)
{
    scene.style.setProperty("--image-ratio", backdrop.naturalWidth / backdrop.naturalHeight);
}
new ResizeObserver(positionFieldOrders).observe(scene);
chooseDirection(directionPicker.querySelector('[data-direction="cinematic"]'));
chooseConcept(location.hash === "#frontline" ? "frontline" : "field");
switchScenario("solo");
