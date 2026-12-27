"use strict";

const $ = id => document.getElementById(id);
const F = Footprints;
const sites = catalog.sites;
const storageKey = "eternalWars.siteFootprints.v1";
const names = {B: "Blocked", V: "Walk on", A: "Adjacent", ".": "Free"};
const palette = {B: ["#6e4937", "#e5aa80"], A: ["#3c508c", "#a9c5ff"], V: ["#237a6b", "#95f9da"], ".": ["#27353e", "#8ba0ae"]};
const hint = {
  B: "Click or drag to block movement. Select an entrance type to change it in place.",
  V: "The hero steps onto this cell. Click a grid cell to move the entrance.",
  A: "The hero pays the step cost and stops beside this blocked cell. Click to move it.",
  ".": "Click or drag to leave walkable space. The entrance must stay on the grid."
};
const changed = item => !F.same(item.rows, item.original);
const dims = rows => rows[0].length + " × " + rows.length;
const dataURI = image => "data:image/webp;base64," + image.data;
let plan = F.initial(sites);
let alternate = false;
let selected = 0, variant = 0, angle = 0, zoom = 1, brush = "B", filtered = [];
let drag = null, noticeTimer, pending, recovery = false;
const historyById = new Map();
const item = () => plan[selected];
const site = () => sites[selected];
const historyFor = () => historyById.get(site().id);
const match = id => sites.findIndex(s => s.id === id);

function notify(text) {
  $("toast").textContent = text;
  $("toast").hidden = false;
  clearTimeout(noticeTimer);
  noticeTimer = setTimeout(() => $("toast").hidden = true, 4000);
}
function payload() {
  return {version: 3, selected: site().id, sites: plan};
}
function save() {
  if (recovery) return;
  try {
    localStorage.setItem(storageKey, JSON.stringify(payload()));
    $("save").textContent = "Saved locally";
  } catch {
    $("save").textContent = "Session only · export to save";
  }
}
function restoreSession() {
  try {
    const raw = localStorage.getItem(storageKey);
    if (!raw) {
      save();
      return;
    }
    const session = JSON.parse(raw);
    plan = F.restore(sites, session);
    selected = Math.max(0, match(session.selected));
    $("save").textContent = "Draft restored";
  } catch {
    recovery = true;
    $("save").textContent = "Session only · export to save";
    notify("Could not resume a compatible draft. Export your work before closing.");
  }
}
function download() {
  const blob = new Blob([JSON.stringify(payload(), null, 2)], {type: "application/json"});
  const link = document.createElement("a");
  link.href = URL.createObjectURL(blob);
  link.download = "site-footprints.json";
  link.click();
  setTimeout(() => URL.revokeObjectURL(link.href), 5000);
}
$("export").onclick = download;
$("load").onclick = () => $("file").click();
$("file").onchange = async event => {
  const file = event.target.files[0];
  event.target.value = "";
  if (!file) return;
  try {
    if (file.size > 4000000) throw Error("File too large for a footprint plan.");
    const proposed = JSON.parse(await file.text());
    const next = F.restore(sites, proposed);
    pending = {next, index: Math.max(0, match(proposed.selected))};
    $("summary").textContent = "Import " + next.length + " sites with " + next.filter(changed).length +
      " changes and " + next.filter(p => p.reviewed).length + " reviews.";
    $("importDialog").returnValue = "";
    $("importDialog").showModal();
  } catch (error) {
    notify(error instanceof SyntaxError ? "That file is not valid JSON." : error.message);
  }
};
$("importDialog").onclose = () => {
  if ($("importDialog").returnValue === "import") {
    plan = pending.next;
    historyById.clear();
    clearFilters();
    choose(pending.index);
    notify("Plan imported.");
  }
  pending = null;
};

for (const group of [...new Set(sites.map(s => s.group))].sort()) $("group").add(new Option(group, group));
const buttons = sites.map((s, i) => {
  const button = document.createElement("button");
  const thumb = new Image();
  thumb.loading = "lazy";
  thumb.alt = "";
  const text = document.createElement("span");
  text.textContent = s.name;
  text.append(document.createElement("em"));
  button.append(thumb, text, document.createElement("b"));
  button.onclick = () => choose(i);
  $("sites").append(button);
  return button;
});
const empty = document.createElement("p");
empty.className = "scope";
empty.textContent = "No matching sites. Change the search or filters.";
$("sites").append(empty);
const removables = sites.filter(s => s.removable).length;
$("scope").textContent = (sites.length - removables) + " persistent · " + removables + " removable · " + Object.keys(views).length + " models. Creature dwellings excluded.";
$("bar").max = sites.length;

const queryText = () => $("search").value.trim().toLowerCase();
const variantMatch = (s, query) => s.models.findIndex(m => m.label.toLowerCase().includes(query));
function list() {
  const query = queryText();
  const scope = $("scopeFilter").value, entrance = $("entranceFilter").value;
  const status = $("status").value, group = $("group").value;
  filtered = [];
  sites.forEach((s, i) => {
    const p = plan[i], button = buttons[i];
    const visible = (!group || s.group === group) &&
      (!scope || s.removable === (scope === "removable")) &&
      (!entrance || F.entrance(p.rows) === entrance) &&
      (!query || [s.name, s.id, s.kind, s.group].join(" ").toLowerCase().includes(query) || variantMatch(s, query) >= 0) &&
      (!status || (status === "Changed" ? changed(p) : status === "Reviewed" ? p.reviewed : !p.reviewed));
    button.hidden = !visible;
    if (!visible) return;
    filtered.push(i);
    button.setAttribute("aria-current", i === selected ? "true" : "false");
    button.querySelector("em").textContent = dims(p.rows) + " · " + names[F.entrance(p.rows)] + (s.models.length > 1 ? "  ·  " + s.models.length + " models" : "");
    const mark = button.lastElementChild;
    mark.className = changed(p) ? "changed" : "";
    mark.textContent = (changed(p) ? "●" : "") + (p.reviewed ? " ✓" : "");
    mark.title = [changed(p) && "Changed", p.reviewed && "Reviewed"].filter(Boolean).join(" · ");
  });
  const done = plan.filter(s => s.reviewed).length;
  $("bar").value = done;
  $("progress").textContent = done + " / " + sites.length + " reviewed · " + plan.filter(changed).length + " changed";
  $("count").textContent = filtered.length + " of " + sites.length;
  empty.hidden = !!filtered.length;
  $("position").textContent = filtered.includes(selected) ? (filtered.indexOf(selected) + 1) + " of " + filtered.length : "Outside filter";
  $("prev").disabled = $("next").disabled = !filtered.length || (filtered.length === 1 && filtered[0] === selected);
}
const thumbs = new IntersectionObserver(entries => {
  for (const {target, isIntersecting} of entries) {
    if (!isIntersecting) continue;
    const s = sites[buttons.indexOf(target)];
    target.firstElementChild.src = dataURI(views[s.models[0].file].images[0]);
    thumbs.unobserve(target);
  }
}, {root: $("sites"), rootMargin: "200px"});
buttons.forEach(b => thumbs.observe(b));

function clearFilters() {
  $("search").value = $("group").value = $("status").value = $("scopeFilter").value = $("entranceFilter").value = "";
}
function choose(index, persist = true) {
  selected = index;
  alternate = false;
  $("facing").hidden = !site().canMirror && !site().canRotate;
  $("facing").textContent = site().canRotate ? "Vertical" : "Mirror";
  $("facing").title = "Preview the other placement. Edits use the original footprint.";
  $("facing").setAttribute("aria-pressed", "false");
  variant = Math.max(0, variantMatch(site(), queryText()));
  zoom = 1;
  if (!historyById.has(site().id)) historyById.set(site().id, {undo: [], redo: []});
  $("name").textContent = site().name;
  $("family").textContent = site().group + (site().removable ? " · Removable" : " · Persistent");
  $("object").textContent = site().id;
  $("variant").replaceChildren(...site().models.map((m, i) => new Option(m.label, i)));
  $("variant").value = String(variant);
  $("variant").hidden = site().models.length < 2;
  $("variant").title = "All model variants use the same footprint";
  $("notes").value = item().notes;
  update();
  if (!buttons[index].hidden) buttons[index].scrollIntoView({block: "nearest"});
  if (persist) save();
}
for (const id of ["search", "group", "status", "scopeFilter", "entranceFilter"]) $(id).oninput = () => {
  list();
  if (filtered.length && !filtered.includes(selected)) choose(filtered[0]);
  else if (filtered.length && id === "search") {
    variant = Math.max(0, variantMatch(site(), queryText()));
    $("variant").value = String(variant);
    draw();
  }
};
function neighbour(step, onlyOpen = false) {
  const next = step > 0 ? filtered : [...filtered].reverse();
  const candidates = next.filter(i => i !== selected && (!onlyOpen || !plan[i].reviewed));
  return candidates.find(i => step * (i - selected) > 0) ?? candidates[0];
}
function move(step) {
  const index = neighbour(step);
  if (index !== undefined) choose(index);
}
$("prev").onclick = () => move(-1);
$("next").onclick = () => move(1);
$("reviewed").onchange = event => {
  item().reviewed = event.target.checked;
  update();
  save();
};
$("accept").onclick = () => {
  item().reviewed = true;
  list();
  const next = neighbour(1, true);
  if (next !== undefined) choose(next);
  else {
    update();
    save();
    notify("No more unreviewed sites in this selection.");
  }
};
$("notes").oninput = event => {
  item().notes = event.target.value;
  save();
};

function selectBrush(value) {
  brush = value;
  document.querySelectorAll("[data-brush]").forEach(b =>
    b.setAttribute("aria-pressed", b.dataset.brush === brush ? "true" : "false"));
  $("hint").textContent = hint[brush === "E" ? F.entrance(item().rows) : brush];
}
function setEntrance(value) {
  const rows = item().rows;
  change(F.paint(rows, ...F.visit(rows), value));
  selectBrush("E");
}
document.querySelectorAll("[data-entrance]").forEach(b => b.onclick = () => setEntrance(b.dataset.entrance));
document.querySelectorAll("[data-brush]").forEach(b => b.onclick = () => selectBrush(b.dataset.brush));

function change(rows, remember = true) {
  if (F.same(rows, item().rows)) return;
  if (remember) {
    historyFor().undo.push(item().rows);
    if (historyFor().undo.length > 100) historyFor().undo.shift();
    historyFor().redo = [];
  }
  item().rows = rows;
  item().reviewed = false;
  update();
  save();
}
function step(from, to) {
  const history = historyFor();
  if (!history[from].length) return;
  history[to].push(item().rows);
  change(history[from].pop(), false);
}
$("undo").onclick = () => step("undo", "redo");
$("redo").onclick = () => step("redo", "undo");
$("reset").onclick = () => change(item().original);
document.querySelectorAll("[data-resize]").forEach(b => b.onclick = event => {
  const [axis, sign] = b.dataset.resize;
  const rows = item().rows;
  const result = F.resize(rows, axis, sign === "+" ? 1 : -1, event.shiftKey);
  if (result === rows) notify("Move the interaction cell away from that edge before shrinking.");
  else change(result);
});

function cell(button, rows, x, y) {
  const value = rows[y][x];
  button.dataset.index = y * rows[0].length + x;
  button.textContent = value === "." ? "·" : value;
  button.className = value === "." ? "free" : value;
  button.setAttribute("aria-label", names[value] + " · column " + (x+1) + ", row " + (y+1));
}
function sizeGrid() {
  const rows = item().rows, grid = $("grid"), board = grid.parentElement;
  const side = Math.max(8, Math.floor(Math.min(74,
    (board.clientWidth - 20) / rows[0].length - 3, (board.clientHeight - 20) / rows.length - 3)));
  grid.style.gridTemplateColumns = "repeat(" + rows[0].length + "," + side + "px)";
  grid.style.gridAutoRows = side + "px";
  grid.style.setProperty("--digit", Math.max(9, Math.min(24, side * .52)) + "px");
}
function update() {
  const p = item(), rows = p.rows, w = rows[0].length, h = rows.length;
  const grid = $("grid");
  if (grid.childElementCount !== w*h) {
    grid.replaceChildren(...Array.from({length: w*h}, () => document.createElement("button")));
  }
  Array.from(grid.children).forEach((b, i) => cell(b, rows, i % w, Math.floor(i/w)));
  sizeGrid();
  $("cols").textContent = w;
  $("rows").textContent = h;
  for (const b of document.querySelectorAll("[data-resize]")) {
    const [axis, sign] = b.dataset.resize;
    b.disabled = (axis === "x" ? w : h) === (sign === "+" ? F.maxSide : 1);
  }
  const [x,y] = F.visit(rows);
  document.querySelectorAll("[data-entrance]").forEach(b =>
    b.setAttribute("aria-pressed", String(b.dataset.entrance === rows[y][x])));
  selectBrush(brush);
  $("visit").className = rows[y][x];
  const occupied = rows.join("").split("B").length;
  const blocked = occupied - (rows[y][x] === "V" ? 1 : 0);
  $("occupied").textContent = occupied + " occupied · " + blocked + " blocked";
  $("visit").textContent = names[rows[y][x]] + " " + (x+1) + ", " + (y+1);
  $("current").textContent = p.original.join(" / ");
  $("proposed").textContent = rows.join(" / ");
  $("state").textContent = changed(p) ? "Changed" : p.reviewed ? "Reviewed" : "";
  $("reviewed").checked = p.reviewed;
  $("undo").disabled = !historyFor().undo.length;
  $("redo").disabled = !historyFor().redo.length;
  $("reset").disabled = !changed(p);
  const related = sites.filter(s => s.id === site().becomes || s.becomes === site().id);
  const links = $("links");
  links.replaceChildren();
  if (related.length) {
    links.append(site().becomes ? "Becomes " : "Converted from ");
    for (const s of related) {
      const b = document.createElement("button");
      b.textContent = s.name;
      b.onclick = () => { clearFilters(); choose(match(s.id)); };
      links.append(b);
    }
  }
  const warnings = [];
  if (related.some(s => !F.same(plan[match(s.id)].rows, rows))) warnings.push("Conversion footprints differ.");
  if (x > 0 && y > 0 && x < w-1 && y < h-1 &&
      [-1,0,1].every(dy => !rows[y+dy].slice(x-1,x+2).includes("."))) warnings.push("Interaction point is surrounded by blocked cells.");
  $("warning").textContent = warnings.join(" ");
  $("guide").textContent = site().yard ? "The hero approaches the yard from outside. Compare all conversion stages." :
    site().kind === "Artifact" ? "All artifacts in this tier share one footprint. Select a model above to compare them." :
    site().removable ? "This object disappears after collection or passage. The entrance type applies until then." :
    site().models.length > 1 ? "All regional models share these cells. Switch variants to check the approach." :
    site().kind === "OneWayGateExit" ? "The visit cell is the portal landing point." :
    site().kind === "MagiEye" ? "The eye is a viewing target. V marks its position." :
    site().kind === "CombatPlace" ? "The arena marker is blocked. Both champions start outside it." :
    site().canRotate ? "Vertical previews the same gate across an east–west route. Edits use the horizontal plan." :
    site().canMirror ? "Mirror previews a left–right flip in the model view. Edits use the original plan." :
    "Click the model grid or the plan to paint. Top shows the footprint from above.";
  list();
  draw();
}

const svg = $("scene");
function shape(tag, attrs, text) {
  const node = document.createElementNS(svg.namespaceURI, tag);
  for (const [k,v] of Object.entries(attrs)) node.setAttribute(k, v);
  if (text) node.textContent = text;
  return node;
}
let modelImage;
function draw() {
  const width = svg.clientWidth, height = svg.clientHeight;
  if (!width || !height) return;
  const rows = item().rows;
  const mirror = alternate && site().canMirror, rotate = alternate && site().canRotate;
  const {w,h,index: sourceIndex} = F.preview(rows, mirror, rotate);
  const {file, layout} = site().models[variant];
  const pose = angle + (alternate ? 4 : 0);
  const ref = views[file], view = ref.images[pose];
  const project = (x,y) => F.project(view, x-w/2, y-h/2);
  const dx = (layout?.offsetX ?? 0) * (mirror ? -1 : 1), dz = layout?.offsetZ ?? 0;
  const mid = F.project(view, rotate ? -dz : dx, rotate ? dx : dz, ref.height/2 + (site().kind === "Artifact" ? .13 : 0));
  const corners = [project(0,0), project(0,h), project(w,h), project(w,0),
    mid.map(n => n-view.size/2), mid.map(n => n+view.size/2)];
  const min = [0,1].map(i => Math.min(...corners.map(p => p[i])));
  const max = [0,1].map(i => Math.max(...corners.map(p => p[i])));
  const scale = zoom * Math.min((width-40)/(max[0]-min[0]), (height-28)/(max[1]-min[1]));
  const pixel = p => [width,height].map((n,i) => n/2 + scale * (p[i]-(min[i]+max[i])/2));
  const xy = (x,y) => pixel(project(x,y));
  const base = shape("g", {}), overlay = shape("g", {});
  const show = $("overlay").checked;
  if (show) {
    for (let y=0; y<h; y++) for (let x=0; x<w; x++) {
      const index = sourceIndex(x, y), type = rows[Math.floor(index / rows[0].length)][index % rows[0].length];
      const points = [xy(x,y),xy(x+1,y),xy(x+1,y+1),xy(x,y+1)].join(" ");
      const [fill,stroke] = palette[type];
      const style = {points,stroke,"stroke-width": F.interaction(type) ? 2 : 1,
        "stroke-dasharray": type === "." ? "5 4" : "none"};
      base.append(shape("polygon", {...style,fill}));
      const visit = F.interaction(type), top = angle === 3;
      overlay.append(shape("polygon", {...style, fill, "data-index": index,
        "stroke-opacity": visit || top ? .96 : .55, "fill-opacity": visit ? .43 : top ? .17 : .04}));
      if ((top || visit) && scale > 22) {
        const [cx,cy] = xy(x+.5,y+.5);
        overlay.append(shape("text", {x:cx, y:cy, fill:stroke, stroke:"#0d181b",
          "paint-order":"stroke","stroke-width":3,"font-weight":700, "font-size": Math.min(20, scale*.4),
          "dominant-baseline":"central","text-anchor":"middle","pointer-events":"none"}, type === "." ? "·" : type));
      }
    }
  }
  if (modelImage?.dataset.source !== file + "/" + pose) {
    modelImage = shape("image", {href:dataURI(view), "data-source":file + "/" + pose});
  }
  const [mx,my] = pixel(mid), side = view.size * scale;
  for (const [key,value] of Object.entries({x:mx-side/2,y:my-side/2,width:side,height:side,opacity:$("opacity").value/100}))
    modelImage.setAttribute(key, value);
  svg.replaceChildren(base,modelImage,overlay);
  $("zoom").textContent = Math.round(100*zoom) + "%";
  $("zoomOut").disabled = zoom <= .5;
  $("zoomIn").disabled = zoom >= 2.5;
}
function setView(index) {
  angle = index;
  document.querySelectorAll("[data-view]").forEach(b =>
    b.setAttribute("aria-pressed", Number(b.dataset.view) === angle ? "true" : "false"));
  draw();
}
document.querySelectorAll("[data-view]").forEach(b => b.onclick = () => setView(Number(b.dataset.view)));
$("facing").onclick = () => {
  alternate = !alternate;
  $("facing").setAttribute("aria-pressed", String(alternate));
  draw();
};
$("zoomOut").onclick = () => { zoom -= .25; draw(); };
$("zoomIn").onclick = () => { zoom += .25; draw(); };
$("zoom").onclick = () => { zoom = 1; draw(); };
$("opacity").oninput = () => modelImage.setAttribute("opacity",$("opacity").value/100);
$("overlay").onchange = draw;
$("variant").onchange = event => { variant = Number(event.target.value); draw(); };

function highlight(index) {
  document.querySelectorAll(".hot").forEach(b => b.classList.remove("hot"));
  if (index != null) document.querySelectorAll('[data-index="' + index + '"]').forEach(b => b.classList.add("hot"));
}
function paint(index) {
  const rows = item().rows, x = index % rows[0].length, y = Math.floor(index / rows[0].length);
  if (F.interaction(rows[y][x]) && brush !== "E" && !drag?.changed) notify("Use Move entrance to relocate this cell first.");
  const out = F.paint(rows, x, y, brush === "E" ? F.entrance(rows) : brush);
  if (out === rows) return;
  change(out, !drag?.changed);
  if (drag) drag.changed = true;
}
for (const el of [$("grid"), svg]) {
  el.addEventListener("pointerdown", event => {
    const index = event.target.dataset.index;
    if (event.button !== 0 || index == null) return;
    drag = {target: el, id: event.pointerId, changed: false};
    paint(Number(index));
    highlight(index);
  });
  el.addEventListener("pointermove", event => {
    const index = document.elementFromPoint(event.clientX,event.clientY)?.dataset.index;
    if (drag?.target === el && drag.id === event.pointerId && index != null && brush !== "E") paint(Number(index));
    highlight(index);
  });
  el.addEventListener("pointerleave", () => highlight(null));
}
$("grid").onclick = event => {
  if (event.detail === 0 && event.target.dataset.index != null) paint(Number(event.target.dataset.index));
};
for (const name of ["pointerup","pointercancel","blur"]) window.addEventListener(name, () => {drag = null;});
window.addEventListener("keydown", event => {
  if ($("importDialog").open || event.target.matches("input,textarea,select") || event.altKey) return;
  const key = event.key.toLowerCase();
  if (event.ctrlKey || event.metaKey) {
    if (key === "z" || key === "y") {
      event.preventDefault();
      $(key === "y" || event.shiftKey ? "redo" : "undo").click();
    }
  } else if (key === "v" || key === "a") setEntrance(key.toUpperCase());
  else if (["b","e","f","."].includes(key)) selectBrush(key === "f" ? "." : key.toUpperCase());
  else if (key === "arrowright" || key === "arrowleft") move(key === "arrowright" ? 1 : -1);
});

restoreSession();
choose(selected,false);
setView(angle);
new ResizeObserver(draw).observe(svg);
new ResizeObserver(sizeGrid).observe($("grid").parentElement);
