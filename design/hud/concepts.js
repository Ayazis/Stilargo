"use strict";

const siteCatalog = {
    safehouse: { name: "Safehouse", use: "Shelter", position: [.44, .491], cost: 50 },
    gate: { name: "Canal Gate", use: "Crossing", position: [.64, .58], cost: 75 },
    quay: { name: "North Quay", use: "Supply route", position: [.6, .35], cost: 90 }
};
const cornerCommands = [
    "move", "distract", "search",
    "stand", "crouch", "prone",
    "aggressive", "defensive", "hold"
];
const cornerSitePosition = [.54, .52];

const conceptRoster = document.createElement("section");
conceptRoster.className = "concept-roster panel";
conceptRoster.setAttribute("aria-label", "Unit roster");
const conceptSites = document.createElement("section");
conceptSites.className = "district-sites";
conceptSites.setAttribute("aria-labelledby", "sites-title");
const conceptParts = {
    map: document.querySelector(".minimap"),
    selection: document.querySelector("#selection"),
    operations: document.querySelector(".management"),
    roster: conceptRoster,
    sites: conceptSites
};
const launcher = document.querySelector("#operations-launcher");
const classicLauncher = launcher.innerHTML;
const mapSites = document.querySelector("#map-sites");
let concept = "classic";
let radioOpen = false;
let fieldOrdersOpen = true;

function chooseConcept(name)
{
    concept = name;
    scene.dataset.concept = name;
    const layout = find(`#layout-${name}`).content.cloneNode(true);
    layout.querySelectorAll("[data-icon]").forEach(element => {
        element.innerHTML = drawIcon(element.dataset.icon);
    });
    layout.querySelectorAll("[data-slot]").forEach(slot => {
        slot.append(...slot.dataset.slot.split(" ").map(part => conceptParts[part]));
    });
    find("#layout-mount").replaceChildren(layout);
    document.querySelectorAll("[data-concept-choice]").forEach(button => {
        button.setAttribute("aria-pressed", String(button.dataset.conceptChoice === name));
    });
    find("#classic-dock-control").hidden = name !== "classic";
    find("#map-name").textContent = { command: "Tactical map", district: "North Bank atlas" }[name] ?? "Minimap";
    mapSites.hidden = !["district", "corners"].includes(name);
    radioOpen = false;
    fieldOrdersOpen = true;
    activeOperations = name === "district" ? "territory" : null;
    renderLauncher();
    if (session)
    {
        render();
    }
}

function renderLauncher()
{
    const controls = `<nav class="operations-buttons" aria-label="Operations">
        <button type="button" data-panel="forces" aria-controls="operations" aria-expanded="false">${icon("army")}Forces</button>
        <button type="button" data-panel="territory" aria-controls="operations" aria-expanded="false">${icon("flag")}${concept === "district" ? "Property" : "Territory"}</button>
    </nav>`;
    const layouts = {
        classic: classicLauncher,
        field: `<button type="button" class="radio-toggle" data-panel="radio" aria-controls="radio-menu" aria-expanded="false">${icon("radio")}<span>Radio</span><kbd>O</kbd></button><div id="radio-menu" hidden>${controls}</div>`,
        command: `<div class="panel-heading"><h2>${icon("radio")}Command desk</h2><kbd>O</kbd></div>${controls}`,
        district: controls,
        corners: controls,
        frontline: controls
    };
    launcher.innerHTML = layouts[concept];
}

function updateRadio()
{
    const menu = find("#radio-menu");
    if (menu)
    {
        menu.hidden = !radioOpen;
        find(".radio-toggle").setAttribute("aria-expanded", String(radioOpen));
    }
}

function renderConceptRoster()
{
    if (concept === "classic")
    {
        return;
    }
    conceptRoster.hidden = concept === "field" && scenario === "solo";
    const units = session.units.map((unit, index) => {
        const label = concept === "command" ? `<small>${unit.count > 1 ? `${unit.count} soldiers` : unit.role}</small>` : "";
        const condition = concept === "command"
            ? `<span class="roster-condition"><span>${unit.health}%</span><i style="--health:${unit.health}%"></i></span>`
            : "";
        const pressed = session.current === index || scenario === "solo";
        return `<button type="button" data-unit="${index}" data-focus="unit-${index}" aria-pressed="${pressed}" aria-keyshortcuts="${index + 1}">
            <kbd>${index + 1}</kbd><span><strong>${unit.name}</strong>${label}</span>${condition}</button>`;
    }).join("");
    const all = scenario === "solo" ? "" : `<button type="button" class="roster-all" data-unit="all" data-focus="unit-all" aria-pressed="${session.current === null}">${icon("group")} All</button>`;
    const roster = `<div class="panel-heading"><h2>${icon("group")}Roster</h2>${all}</div><div class="concept-units">${units}</div>`;
    if (concept === "frontline")
    {
        renderView(conceptRoster, renderFrontlineStatus(summary()) + (scenario === "solo" ? "" : roster));
        return;
    }
    if (concept === "corners")
    {
        renderView(conceptRoster, renderCornerStatus(summary()) + (scenario === "solo" ? "" : roster));
        return;
    }
    renderView(conceptRoster, roster);
}

function renderFrontlineStatus(info)
{
    const [posture, noise] = postures[session.posture];
    const count = session.units.reduce((total, unit) => total + unit.count, session.reserve);
    const single = info.count === 1;
    const detail = single ? `${posture} · ${noise} m` : `${info.count} selected`;
    return `<div class="frontline-resources">
        <span>${icon("group")}Troops<strong>${count}/${capacity}</strong></span>
        <span>${icon("plus")}Cash<strong>$${session.cash}</strong></span>
        <span>${icon("house")}Held<strong>${session.holdings}</strong></span>
        <span>${icon("radio")}Reserve<strong>${session.reserve}</strong></span>
    </div>
    <div class="frontline-unit" title="${info.name} · ${info.role}">
        <div class="frontline-portrait"><strong>${info.name}</strong></div>
        <span class="condition-track" aria-label="Condition ${info.health}%"><i style="width:${info.health}%"></i></span>
        <span>${icon(single ? "sound" : "group")}${detail}</span>
        <span>${icon(session.stance)}${stances[session.stance]}</span>
    </div>${inspectLeadButton()}`;
}

function renderCornerStatus(info)
{
    const [posture, noise] = postures[session.posture];
    const detail = info.count === 1 ? `${posture} · ${noise} m footsteps` : stances[session.stance];
    const inspect = inspectLeadButton();
    return `<div class="corner-status">
        <div class="concept-identity"><span class="unit-symbol">${icon(info.count === 1 ? "person" : "group")}</span><div class="selection-title"><h2>${info.name}</h2><p>${info.role}</p></div></div>
        <div class="corner-condition"><span>Condition</span><strong>${info.health}%</strong><span class="condition-track" aria-hidden="true"><i style="width:${info.health}%"></i></span></div>
        <div class="corner-detail">${icon(info.count === 1 ? "sound" : "defensive")}<span>${detail}</span></div>
        ${inspect}
    </div>`;
}

function inspectLeadButton()
{
    return scenario === "army" && session.current !== null
        ? `<button type="button" class="inspect-lead" data-inspect data-focus="inspect">${session.inspecting ? "Return to group" : "Inspect squad lead"}</button>`
        : "";
}

function renderConceptSelection(info, commandNames)
{
    if (concept === "frontline")
    {
        const orders = [
            "hold", "move", "distract", "search",
            "stand", "crouch", "prone", null,
            "aggressive", "defensive", null, null
        ];
        const slots = orders.map(name => name ? commandButton(name) : '<span class="empty-slot" aria-hidden="true"></span>');
        return `<div class="frontline-grid" aria-label="Orders">${slots.join("")}</div>`;
    }
    if (concept === "corners")
    {
        return `<div class="panel-heading"><h2>${icon("corners")}Orders</h2><span>${info.count} selected</span></div>
        <div class="corner-command-grid" aria-label="Command slots">${cornerCommands.map(commandButton).join("")}</div>`;
    }
    const symbol = info.count === 1 ? "person" : "group";
    const condition = `<span class="condition-track" aria-hidden="true"><i style="width:${info.health}%"></i></span>`;
    const inspect = inspectLeadButton();
    if (concept === "field")
    {
        const [posture, noise] = postures[session.posture];
        const title = info.count === 1 ? `${posture} · ${noise} m footsteps` : info.role;
        const expanded = fieldOrdersOpen ? `<div class="field-palette" id="field-palette">${commandNames.map(commandButton).join("")}${inspect}</div>` : "";
        return `<button class="field-unit" type="button" data-field-orders data-focus="field-orders" aria-expanded="${fieldOrdersOpen}" aria-controls="field-palette">
            ${icon(symbol)}<span><strong>${info.name}</strong><small>${title}</small></span><span class="field-condition">${info.health}%${condition}</span>${icon("chevron")}</button>${expanded || '<div id="field-palette" hidden></div>'}`;
    }
    const identity = `<div class="concept-identity"><span class="unit-symbol">${icon(symbol)}</span><div class="selection-title"><h2>${info.name}</h2><p>${info.role}</p></div><div class="condition"><span>Condition <strong>${info.health}%</strong></span>${condition}</div>${inspect}</div>`;
    if (concept === "command")
    {
        const actions = commandNames.filter(name => !Object.hasOwn(stances, name)).map(commandButton).join("");
        const stance = Object.keys(stances).map(commandButton).join("");
        return `${identity}<div class="deck-orders"><div class="order-block"><h3>Orders</h3><div class="commands">${actions}</div></div><div class="order-block"><h3>Rules of engagement</h3><div class="commands">${stance}</div></div></div>`;
    }
    return `${identity}<div class="atlas-order-bar commands" aria-label="Field orders">${commandNames.map(commandButton).join("")}</div>`;
}

function positionFieldOrders()
{
    if (concept !== "field")
    {
        return;
    }
    const image = find("#image-plane").getBoundingClientRect();
    const frame = scene.getBoundingClientRect();
    const [x, y] = focusedUnit().position;
    selection.parentElement.style.setProperty("--unit-x", `${image.left - frame.left + x * image.width}px`);
    selection.parentElement.style.setProperty("--unit-y", `${image.top - frame.top + y * image.height}px`);
}

function renderPropertyMarkers()
{
    if (mapSites.hidden)
    {
        return;
    }
    const sites = concept === "district" ? Object.entries(siteCatalog) : [["safehouse", siteCatalog.safehouse]];
    const markers = sites.map(([id, site]) => {
        const pressed = id === session.site && activeOperations === "territory";
        const position = concept === "corners" ? cornerSitePosition : site.position;
        return `<button type="button" class="map-site" data-site="${id}" data-focus="map-${id}" style="${positionStyle(position)}" aria-pressed="${pressed}" aria-label="Inspect ${site.name}" title="${site.name}">${icon("diamond")}</button>`;
    }).join("");
    renderView(mapSites, markers);
    if (concept !== "district")
    {
        return;
    }
    const entries = sites.map(([id, site]) => {
        const pressed = id === session.site && activeOperations === "territory";
        const status = siteStatus(session.sites[id]);
        return `<button type="button" data-site="${id}" data-focus="site-${id}" aria-pressed="${pressed}">${icon("house")}<span><strong>${site.name}</strong><small>${site.use}</small></span><span class="site-state">${status}</span></button>`;
    }).join("");
    renderView(conceptSites, `<div class="panel-heading"><h2 id="sites-title">Properties</h2><span>${session.holdings} held</span></div><div class="property-list">${entries}</div>`);
}

function cornerSiteMarker()
{
    if (concept !== "corners")
    {
        return "";
    }
    const status = siteStatus(session.sites.safehouse);
    return `<button type="button" class="corner-site" data-site="safehouse" data-focus="world-safehouse" aria-controls="operations" aria-expanded="${activeOperations === "territory"}">
        ${icon("house")}<span><strong>Safehouse</strong><small>${status}</small></span></button>
        <span class="corner-site-outline" aria-hidden="true"></span>`;
}

function siteStatus(site)
{
    if (site.repaired)
    {
        return "Fortified";
    }
    return site.claimed ? "Secured" : "Unclaimed";
}

function selectSite(id)
{
    const position = concept === "corners" ? cornerSitePosition : siteCatalog[id].position;
    if (session.targeting)
    {
        issueOrder(session.targeting, position);
        return;
    }
    session.site = id;
    session.mapCursor = position;
    activeOperations = "territory";
    renderMap();
    renderOperations();
}

function currentSite()
{
    const id = concept === "district" ? session.site : "safehouse";
    return { ...siteCatalog[id], ...session.sites[id] };
}
