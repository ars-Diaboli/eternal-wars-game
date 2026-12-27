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
  assert.throws(() => F.restore(sites, {...source, version:3}));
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
