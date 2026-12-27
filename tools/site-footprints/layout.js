"use strict";

// Pure row operations shared by the standalone page and the Node tests.
const Footprints = (() => {
  const maxSide = 16;
  const same = (a, b) => a.length === b.length && a.every((r, i) => r === b[i]);
  const interaction = type => type === "V" || type === "A";
  function valid(rows) {
    return Array.isArray(rows) && rows.length > 0 && rows.length <= maxSide &&
      rows.every(row => typeof row === "string" && row.length === rows[0].length &&
        row.length <= maxSide && /^[BVA.]+$/.test(row)) && rows.join("").split(/[VA]/).length === 2;
  }
  function visit(rows) {
    const y = rows.findIndex(r => /[VA]/.test(r));
    return [rows[y].search(/[VA]/), y];
  }
  function entrance(rows) {
    const [x,y] = visit(rows);
    return rows[y][x];
  }
  function paint(rows, x, y, brush) {
    const old = rows[y]?.[x];
    if (!old || old === brush || (interaction(old) && !interaction(brush)) || !["B", "V", "A", "."].includes(brush)) return rows;
    return rows.map((line, i) => {
      const row = interaction(brush) ? line.replace(/[VA]/, ".") : line;
      return i === y ? row.slice(0, x) + brush + row.slice(x + 1) : row;
    });
  }
  function resize(rows, axis, delta, start) {
    const width = rows[0].length + (axis === "x" ? delta : 0);
    const height = rows.length + (axis === "y" ? delta : 0);
    if (Math.min(width, height) < 1 || Math.max(width, height) > maxSide) return rows;
    const dx = start && axis === "x" ? delta : 0;
    const dy = start && axis === "y" ? delta : 0;
    const result = Array.from({length: height}, (_, y) =>
      Array.from({length: width}, (_, x) => rows[y - dy]?.[x - dx] || ".").join(""));
    return valid(result) ? result : rows;
  }
  function initial(catalog) {
    return catalog.map(({id, rows}) => ({id, original: rows, rows, reviewed: false, notes: ""}));
  }
  function restore(catalog, plan) {
    // v1 predates removables. Both v1 and v2 have a second, now retired combat place.
    const persistent = plan?.version === 1;
    const legacy = persistent || plan?.version === 2;
    const twoPlaces = legacy && catalog.some(s => s.id === "combat-place");
    const count = catalog.filter(s => !persistent || !s.removable).length + Number(twoPlaces);
    if ((!legacy && plan?.version !== 3) || !Array.isArray(plan.sites) || plan.sites.length !== count)
      throw Error("Choose a complete footprint plan exported by this tool.");
    const byId = new Map(plan.sites.map(s => [s?.id, s]));
    function checked(id, expected) {
      const item = byId.get(id);
      if (!item || !valid(item.original) || !same(expected, item.original))
        throw Error("The catalog differs for " + id + ". Your current draft was kept.");
      if (!valid(item.rows) || typeof item.reviewed !== "boolean" ||
          typeof item.notes !== "string" || item.notes.length > 2000)
        throw Error("Invalid draft for " + id + ". Use rectangular rows and exactly one V or A.");
      return item;
    }
    if (twoPlaces) checked("combat-place.vertical", ["B", "V"]);
    return catalog.map(site => {
      if (persistent && site.removable) return initial([site])[0];
      const {id, rows} = site;
      const item = checked(id, legacy ? site.legacyRows ?? rows : rows);
      let proposed = item.rows;
      if (legacy && (same(proposed, item.original) ||
          (["mine.ore", "sphinx"].includes(id) && same(proposed, [...rows, "..."])))) proposed = rows;
      return {id, original: rows, rows: proposed, reviewed: item.reviewed, notes: item.notes};
    });
  }

  // An orientation is a placement preview. Keep all edits and exports in authored coordinates.
  function preview(rows, mirror, rotate) {
    const width = rows[0].length, height = rows.length;
    return {
      w: rotate ? height : width,
      h: rotate ? width : height,
      index: (x, y) => rotate ? (height - 1 - x) * width + y : y * width + (mirror ? width - 1 - x : x)
    };
  }
  // Ground-plane offsets from the centre in cells. Camera angles match render.gd.
  function project(view, x, z, height = 0) {
    const a = view.yaw * Math.PI / 180, b = view.pitch * Math.PI / 180;
    return [x * Math.cos(a) - z * Math.sin(a),
      (x * Math.sin(a) + z * Math.cos(a)) * Math.sin(b) - height * Math.cos(b)];
  }
  return {maxSide, same, interaction, valid, visit, entrance, paint, resize, initial, restore, preview, project};
})();
if (typeof module !== "undefined") module.exports = Footprints;
