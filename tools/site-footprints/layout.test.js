"use strict";

const assert = require("node:assert/strict");
const test = require("node:test");
const F = require("./layout.js");
const mine = ["BBB", "BBB", ".V."];
test("adjacent interaction replaces the walk-on cell and survives export", () => {
  const adjacent = F.paint(mine, 1, 2, "A");
  assert.deepEqual(adjacent, ["BBB", "BBB", ".A."]);
  assert.deepEqual(F.visit(adjacent), [1,2]);
  assert.ok(F.valid(adjacent));
  const catalog = [{id:"mine", rows:mine}];
  const sites = F.initial(catalog);
  sites[0].rows = adjacent;
  assert.deepEqual(F.restore(catalog, JSON.parse(JSON.stringify({version:1, sites})))[0].rows, adjacent);
  for (const bad of [["AV"], ["AA"], ["VA"]]) assert.equal(F.valid(bad), false);
  assert.deepEqual(F.paint(adjacent, 1, 2, "B"), adjacent);
  assert.deepEqual(F.paint(adjacent, 2, 1, "V"), ["BBB", "BBV", "..."]);
  assert.deepEqual(F.resize(["A."], "x", -1, true), ["A."]);
  assert.deepEqual(F.paint(adjacent, 1, 2, "V"), mine);
});

test("one interaction stays occupied and cannot be erased", () => {
  for (const bad of [[], [""], ["V." ,"B"], ["VV"], ["VBV"], ["BBB"], ["V?"], ["V", null]])
    assert.equal(F.valid(bad), false);
  assert.equal(F.valid(["V"]), true);
  assert.deepEqual(F.visit(mine), [1,2]);
  assert.equal(F.paint(mine, 1, 2, "."), mine);
  assert.equal(F.paint(mine, 1, 2, "B"), mine);
  const moved = F.paint(mine, 2, 1, "V");
  assert.deepEqual(moved, ["BBB","BBV","..."]);
  assert.deepEqual(F.paint(moved, 1, 2, "B"), ["BBB","BBV",".B."]);
  assert.deepEqual(mine, ["BBB", "BBB", ".V."]);
});

test("resizing from each edge is reversible and cannot trim the visit", () => {
  for (const axis of ["x", "y"]) for (const start of [true, false]) {
    const larger = F.resize(mine, axis, 1, start);
    assert.deepEqual(F.resize(larger, axis, -1, start), mine);
    assert.deepEqual(F.visit(larger), [axis === "x" && start ? 2 : 1, axis === "y" && start ? 3 : 2]);
  }
  assert.equal(F.resize(mine, "y", -1, false), mine);
  assert.deepEqual(F.resize(["V."], "x", -1, true), ["V."]);
});

test("draft round trip keeps one shared footprint per ID and rejects stale or invalid plans", () => {
  const sites = [{id:"mine.ore", rows:mine}, {id:"sign", rows:["BV"]}];
  const items = F.initial(sites);
  items[0].rows = ["BBB","BVB"];
  items[1].notes = "Check eastern approach";
  items[1].reviewed = true;
  const source = {version:1, sites:items};
  assert.deepEqual(F.restore(sites, JSON.parse(JSON.stringify(source))), items);
  for (const change of [{original:["V"]},{id:"sign"},{rows:["VV"]},{notes:5},{reviewed:null}])
    assert.throws(() => F.restore(sites, {version:1, sites:[{...items[0],...change},items[1]]}));
  assert.throws(() => F.restore(sites, {version:1, sites:items.slice(1)}));
  assert.throws(() => F.restore(sites, {...source, version:4}));
});

test("old plans retain their reviewed entrances and add removables with catalog defaults", () => {
  const sites = [{id:"mine", rows:mine, removable:false}, {id:"chest", rows:["A"], removable:true}];
  const old = F.initial(sites.slice(0,1));
  old[0].rows = F.paint(mine, ...F.visit(mine), "A");
  old[0].reviewed = true;
  old[0].notes = "Check access";
  const updated = F.restore(sites, {version:1, sites:old});
  assert.deepEqual(updated, [old[0], F.initial(sites)[1]]);
  assert.equal(F.entrance(updated[0].rows), "A");
  updated[1].rows = ["V"];
  assert.deepEqual(F.restore(sites, {version:2, sites:updated}), updated);
  assert.throws(() => F.restore(sites, {version:2, sites:old}));
  assert.throws(() => F.restore(sites, {version:1, sites:updated.slice(1)}));
});

test("north is up in plan view, rear reverses east and west, elevated points project higher", () => {
  const top = {yaw:0, pitch:90};
  assert.deepEqual(F.project(top, 2, -1), [2,-1]);
  assert.ok(Math.abs(F.project(top, 0, 0, 5)[1]) < 1e-10);
  assert.equal(F.project({yaw:180,pitch:46}, 1, 0)[0], -1);
  assert.ok(F.project({yaw:38,pitch:38}, 0, 0, 1)[1] < 0);
});

test("the approved plan imports into the current catalog, retaining notes and review status", () => {
  const sites = [
    {id:"combat-place", rows:["A"], legacyRows:["BV"]},
    {id:"mine.ore", rows:["BBB","BAB"], legacyRows:mine},
    {id:"sphinx", rows:["BBB","BAB"], legacyRows:["BBB","BVB"]},
    {id:"shrine.1", rows:["B","V"], legacyRows:["BB","BV"]}
  ];
  const prior = F.initial([...sites.map(s => ({id:s.id, rows:s.legacyRows})), {id:"combat-place.vertical", rows:["B","V"]}]);
  prior[0].rows = ["A"];
  prior[1].rows = prior[2].rows = ["BBB","BAB","..."];
  prior[2].notes = "Guard approach";
  prior[2].reviewed = true;
  prior[3].rows = ["B","A"];
  const restored = F.restore(sites, {version:2, sites:prior});
  assert.deepEqual(restored.map(s => s.rows), [["A"],["BBB","BAB"],["BBB","BAB"],["B","A"]]);
  assert.equal(restored[2].notes, "Guard approach");
  assert.equal(restored[2].reviewed, true);
  assert.deepEqual(F.restore(sites, {version:3, sites:restored}), restored);
  prior[4].id = "extra";
  assert.throws(() => F.restore(sites, {version:2, sites:prior}));
});

test("oriented preview clicks edit the authored cell, including rectangular and free cells", () => {
  const flip = F.preview(["BBB","BA."], true, false);
  assert.deepEqual([0,1,2].map(x => flip.index(x,1)), [5,4,3]);
  const gate = F.preview(["BVB"], false, true);
  assert.deepEqual([gate.w, gate.h], [1,3]);
  assert.deepEqual([0,1,2].map(y => gate.index(0,y)), [0,1,2]);
  const turn = F.preview(["BVB","..."], false, true);
  assert.deepEqual([turn.index(0,0), turn.index(1,2)], [3,2]);
});
