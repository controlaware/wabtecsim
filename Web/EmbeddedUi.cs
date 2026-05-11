namespace Wabtec16V250Sim.Web;

/// <summary>
/// The entire web UI as a compile-time constant string.
/// Served directly from memory — no file I/O, no wwwroot needed.
/// </summary>
public static class EmbeddedUi
{
    public const string Html = """
<!DOCTYPE html>
<html lang="en">
<head>
<meta charset="UTF-8">
<meta name="viewport" content="width=device-width, initial-scale=1.0">
<title>Wabtec 16V250 — Multi-Engine Simulator</title>
<style>
*, *::before, *::after { box-sizing: border-box; margin: 0; padding: 0; }
:root {
  --bg:#0d0f12; --bg2:#13161b; --bg3:#1a1e25;
  --border:#252b35; --border2:#2e3540;
  --text:#cdd5e0; --muted:#5a6478; --muted2:#7a8499;
  --green:#28c98a; --green-dim:#1a6b4a;
  --amber:#f0a840; --amber-dim:#7a5218;
  --red:#e85555; --red-dim:#7a2222;
  --blue:#4d9de0; --blue-dim:#1e4a78;
  --mono:'JetBrains Mono','Cascadia Code','Consolas',monospace;
  --sans:'IBM Plex Sans','Segoe UI',system-ui,sans-serif;
}
html,body { height:100%; background:var(--bg); color:var(--text); font-family:var(--mono); font-size:13px; }
.app { display:grid; grid-template-rows:auto auto 1fr; min-height:100vh; }

/* header */
.header { background:var(--bg2); border-bottom:1px solid var(--border); padding:9px 14px;
  display:flex; align-items:center; justify-content:space-between; gap:10px; position:sticky; top:0; z-index:20; }
.header-title { font-size:13px; font-weight:600; letter-spacing:0.06em; color:#e8edf5; }
.header-sub   { font-size:10px; color:var(--muted2); font-family:var(--sans); margin-top:2px; }

/* engine tabs */
.eng-tabs { background:var(--bg2); border-bottom:1px solid var(--border); display:flex; gap:0; overflow-x:auto; }
.eng-tab { padding:8px 16px; cursor:pointer; font-size:11px; font-family:var(--mono);
  color:var(--muted2); border-bottom:2px solid transparent; white-space:nowrap;
  transition:color .15s,border-color .15s; user-select:none; }
.eng-tab:hover { color:var(--text); }
.eng-tab.active { color:var(--green); border-bottom-color:var(--green); }
.eng-tab .tab-badge { display:inline-flex; align-items:center; justify-content:center;
  width:7px; height:7px; border-radius:50%; margin-left:6px; background:var(--muted); transition:background .2s; }
.eng-tab .tab-badge.running  { background:var(--green); box-shadow:0 0 5px var(--green); }
.eng-tab .tab-badge.starting,
.eng-tab .tab-badge.stopping { background:var(--amber); }
.eng-tab .tab-badge.fault,
.eng-tab .tab-badge.estop    { background:var(--red); animation:blink .7s step-end infinite; }

.eng-panel { display:none; }
.eng-panel.active { display:block; }

/* main grid */
.main { padding:10px; display:grid; grid-template-columns:1fr 1fr 1fr; gap:8px; }
.card { background:var(--bg2); border:1px solid var(--border); border-radius:6px; padding:10px 12px; }
.card-title { font-size:9px; letter-spacing:0.12em; color:var(--muted); text-transform:uppercase;
  margin-bottom:10px; font-family:var(--sans); font-weight:600; }
.span3 { grid-column:1/-1; }
.span2 { grid-column:span 2; }

/* controls */
.controls { grid-column:1/-1; display:flex; align-items:center; gap:7px; flex-wrap:wrap; }
.btn { padding:5px 13px; border-radius:4px; border:1px solid var(--border2); background:var(--bg3);
  color:var(--text); cursor:pointer; font-size:12px; font-family:var(--mono); font-weight:500;
  letter-spacing:0.04em; transition:background .12s,opacity .12s; white-space:nowrap; }
.btn:hover:not(:disabled) { background:#22293a; }
.btn:disabled { opacity:0.3; cursor:not-allowed; }
.btn-start { border-color:var(--green-dim); color:var(--green); }
.btn-start:hover:not(:disabled) { background:rgba(40,201,138,.1); }
.btn-stop  { border-color:var(--red-dim); color:var(--red); }
.btn-stop:hover:not(:disabled)  { background:rgba(232,85,85,.1); }
.btn-estop { border-color:var(--red); background:var(--red-dim); color:var(--red); font-weight:700; }
.btn-estop:hover:not(:disabled) { background:rgba(232,85,85,.2); }
.btn-fault { border-color:var(--amber-dim); color:var(--amber); }
.btn-fault:hover:not(:disabled) { background:rgba(240,168,64,.1); }
.btn-clear { border-color:var(--blue-dim); color:var(--blue); }
.btn-clear:hover:not(:disabled) { background:rgba(77,157,224,.1); }

.load-group { display:flex; align-items:center; gap:8px; margin-left:auto;
  background:var(--bg3); border:1px solid var(--border); border-radius:4px; padding:4px 10px; }
.load-label { font-size:10px; color:var(--muted2); font-family:var(--sans); }
input[type=range] { -webkit-appearance:none; appearance:none; width:100px; height:4px;
  border-radius:2px; background:var(--border2); outline:none; cursor:pointer; }
input[type=range]::-webkit-slider-thumb { -webkit-appearance:none; width:13px; height:13px;
  border-radius:50%; background:var(--green); cursor:pointer; }
.load-val { font-size:12px; font-weight:600; color:var(--green); min-width:32px; }

/* gauges */
.gauge-grid { display:grid; grid-template-columns:1fr 1fr 1fr; gap:8px; }
.gauge { display:flex; flex-direction:column; align-items:center; }
.gauge-val { font-size:22px; font-weight:600; line-height:1.1; transition:color .3s; }
.gauge-unit  { font-size:9px; color:var(--muted2); margin-top:1px; }
.gauge-label { font-size:9px; color:var(--muted);  margin-top:4px; font-family:var(--sans); }
.gauge-bar   { width:100%; height:3px; border-radius:2px; background:var(--border); margin:5px 0 2px; overflow:hidden; }
.gauge-fill  { height:100%; border-radius:2px; transition:width .4s ease,background .3s; }
.g-ok   { color:var(--green); }  .g-warn { color:var(--amber); } .g-crit { color:var(--red); }
.f-ok   { background:var(--green); } .f-warn { background:var(--amber); } .f-crit { background:var(--red); }

/* status pill */
.status-pill { display:inline-flex; align-items:center; gap:6px; padding:3px 9px;
  border-radius:4px; font-size:11px; font-weight:600; letter-spacing:0.07em; border:1px solid; }
.dot { width:7px; height:7px; border-radius:50%; background:currentColor; }
.pill-stopped  { background:rgba(232,85,85,.08);  color:var(--red);   border-color:var(--red-dim); }
.pill-starting { background:rgba(240,168,64,.08); color:var(--amber); border-color:var(--amber-dim); animation:pulse 1s ease-in-out infinite; }
.pill-running  { background:rgba(40,201,138,.08); color:var(--green); border-color:var(--green-dim); }
.pill-stopping { background:rgba(240,168,64,.08); color:var(--amber); border-color:var(--amber-dim); }
.pill-fault    { background:rgba(232,85,85,.12); color:var(--red); border-color:var(--red-dim); animation:blink .7s step-end infinite; }
.pill-estop    { background:rgba(232,85,85,.18); color:var(--red); border-color:var(--red); animation:blink .5s step-end infinite; }
@keyframes blink { 50%{opacity:.3} }
@keyframes pulse { 0%,100%{opacity:1} 50%{opacity:.6} }

/* cylinders */
.cyl-grid { display:flex; gap:4px; flex-wrap:wrap; margin-top:6px; }
.cyl { width:30px; height:30px; border-radius:4px; border:1px solid var(--border2);
  display:flex; align-items:center; justify-content:center; font-size:9px; font-weight:600;
  transition:background .3s,color .3s,border-color .3s; }
.cyl-off   { background:var(--bg3); color:var(--muted); border-color:var(--border); }
.cyl-warm  { background:rgba(240,168,64,.15); color:var(--amber); border-color:var(--amber-dim); }
.cyl-ok    { background:rgba(40,201,138,.12); color:var(--green); border-color:var(--green-dim); }
.cyl-fault { background:rgba(232,85,85,.15);  color:var(--red);   border-color:var(--red-dim); animation:blink .8s step-end infinite; }

/* stabilize bar */
.stab-wrap { display:none; align-items:center; gap:8px; margin-top:6px; }
.stab-wrap.vis { display:flex; }
.stab-label { font-size:9px; color:var(--amber); white-space:nowrap; }
.stab-track { flex:1; height:4px; background:var(--border); border-radius:2px; overflow:hidden; }
.stab-fill  { height:100%; background:var(--amber); border-radius:2px; transition:width .25s linear; }

/* faults */
.fault-list { display:flex; flex-direction:column; gap:4px; margin-top:6px; max-height:120px; overflow-y:auto; }
.fault-none { font-size:11px; color:var(--muted); font-family:var(--sans); }
.fault-item { font-size:11px; padding:4px 8px; border-radius:4px; border:1px solid; font-family:var(--mono);
  display:flex; align-items:center; justify-content:space-between; gap:8px; }
.fault-crit { background:rgba(232,85,85,.1);  color:var(--red);   border-color:var(--red-dim); }
.fault-warn { background:rgba(240,168,64,.1); color:var(--amber); border-color:var(--amber-dim); }
.fault-clear-btn { font-size:10px; opacity:0.7; cursor:pointer; padding:1px 5px;
  border-radius:3px; border:1px solid currentColor; background:transparent; color:inherit;
  font-family:var(--mono); transition:opacity .15s; flex-shrink:0; }
.fault-clear-btn:hover { opacity:1; }
.fault-tag-auto { font-size:8px; opacity:0.55; margin-left:4px; font-family:var(--sans); }

/* modbus register map */
.mb-reg-grid { display:grid; grid-template-columns:repeat(6,1fr); gap:4px; margin-top:6px; }
.mb-reg { background:var(--bg3); border:1px solid var(--border); border-radius:4px; padding:5px 6px; }
.mb-addr { font-size:9px;  color:var(--blue);   }
.mb-val  { font-size:11px; color:var(--text);   font-weight:600; margin:1px 0; }
.mb-name { font-size:8px;  color:var(--muted2); font-family:var(--sans); }

.mb-cmd-bar { display:flex; align-items:center; gap:7px; flex-wrap:wrap;
  margin-top:10px; padding-top:8px; border-top:1px solid var(--border); }
.mb-cmd-label { font-size:10px; color:var(--muted2); font-family:var(--sans); }
.mb-input { background:var(--bg3); border:1px solid var(--border2); border-radius:4px;
  padding:4px 7px; font-family:var(--mono); font-size:12px; color:var(--text); width:72px; outline:none; }
.mb-input:focus { border-color:var(--blue); }

.mb-log { background:var(--bg); border:1px solid var(--border); border-radius:4px;
  padding:7px 10px; font-size:10px; max-height:90px; overflow-y:auto; margin-top:8px; line-height:1.7; }
.log-tx   { color:var(--muted2); } .log-sys  { color:var(--blue); }
.log-resp { color:var(--green); } .log-err  { color:var(--red); }

.conn-dot { width:8px; height:8px; border-radius:50%; background:var(--red); display:inline-block; margin-right:5px; }
.conn-dot.ok { background:var(--green); }

/* ── Fault picker modal ──────────────────────────────────────────────────────── */
.modal-backdrop {
  display:none; position:fixed; inset:0; background:rgba(0,0,0,.7);
  z-index:100; align-items:center; justify-content:center;
}
.modal-backdrop.open { display:flex; }
.modal {
  background:var(--bg2); border:1px solid var(--border2); border-radius:8px;
  width:min(720px,95vw); max-height:85vh; display:flex; flex-direction:column;
  box-shadow:0 24px 64px rgba(0,0,0,.6);
}
.modal-header {
  padding:14px 16px; border-bottom:1px solid var(--border);
  display:flex; align-items:center; justify-content:space-between;
}
.modal-title { font-size:13px; font-weight:600; color:#e8edf5; }
.modal-close { background:none; border:none; color:var(--muted2); cursor:pointer;
  font-size:18px; line-height:1; padding:2px 6px; border-radius:3px; }
.modal-close:hover { color:var(--text); background:var(--bg3); }
.modal-search-bar {
  padding:10px 14px; border-bottom:1px solid var(--border);
  display:flex; align-items:center; gap:8px;
}
.modal-search {
  flex:1; background:var(--bg3); border:1px solid var(--border2); border-radius:4px;
  padding:5px 10px; font-family:var(--mono); font-size:12px; color:var(--text); outline:none;
}
.modal-search:focus { border-color:var(--blue); }
.modal-filter-btns { display:flex; gap:4px; }
.filter-btn { padding:3px 10px; border-radius:3px; border:1px solid var(--border2);
  background:var(--bg3); color:var(--muted2); cursor:pointer; font-size:10px; font-family:var(--sans);
  transition:all .12s; }
.filter-btn.active-all  { border-color:var(--blue);  color:var(--blue);  background:rgba(77,157,224,.1); }
.filter-btn.active-warn { border-color:var(--amber); color:var(--amber); background:rgba(240,168,64,.1); }
.filter-btn.active-crit { border-color:var(--red);   color:var(--red);   background:rgba(232,85,85,.1); }
.modal-body { flex:1; overflow-y:auto; padding:10px 14px; display:flex; flex-direction:column; gap:6px; }
.fault-row {
  background:var(--bg3); border:1px solid var(--border); border-radius:5px;
  padding:10px 12px; display:grid; grid-template-columns:auto 1fr auto;
  gap:10px; align-items:start; transition:border-color .15s;
}
.fault-row:hover { border-color:var(--border2); }
.fault-row.active-fault { border-color:var(--amber-dim); background:rgba(240,168,64,.05); }
.fault-row-code { font-size:11px; font-weight:700; color:var(--blue); font-family:var(--mono); white-space:nowrap; }
.fault-row-name { font-size:12px; font-weight:600; color:var(--text); }
.fault-row-desc { font-size:10px; color:var(--muted2); font-family:var(--sans); margin-top:3px; line-height:1.5; }
.fault-row-meta { display:flex; gap:5px; margin-top:5px; flex-wrap:wrap; }
.fault-tag { font-size:9px; padding:1px 6px; border-radius:3px; font-family:var(--sans); border:1px solid; }
.tag-crit  { color:var(--red);   border-color:var(--red-dim);   background:rgba(232,85,85,.1); }
.tag-warn  { color:var(--amber); border-color:var(--amber-dim); background:rgba(240,168,64,.1); }
.tag-trips { color:var(--red);   border-color:var(--red-dim);   background:rgba(232,85,85,.08); }
.tag-nocrit{ color:var(--muted); border-color:var(--border);    background:transparent; }
.fault-row-actions { display:flex; flex-direction:column; gap:5px; align-items:flex-end; }
.inject-btn { padding:4px 12px; border-radius:4px; border:1px solid var(--green-dim); background:rgba(40,201,138,.08);
  color:var(--green); cursor:pointer; font-size:11px; font-family:var(--mono); font-weight:600;
  transition:background .12s; white-space:nowrap; }
.inject-btn:hover { background:rgba(40,201,138,.18); }
.inject-btn:disabled { opacity:0.4; cursor:not-allowed; }
.remove-btn { padding:4px 12px; border-radius:4px; border:1px solid var(--red-dim); background:rgba(232,85,85,.08);
  color:var(--red); cursor:pointer; font-size:11px; font-family:var(--mono); font-weight:600;
  transition:background .12s; white-space:nowrap; }
.remove-btn:hover { background:rgba(232,85,85,.18); }
.active-badge { font-size:9px; color:var(--amber); font-family:var(--sans); white-space:nowrap; }
.modal-footer { padding:10px 14px; border-top:1px solid var(--border);
  display:flex; align-items:center; justify-content:space-between; gap:10px; }
.modal-footer-info { font-size:10px; color:var(--muted2); font-family:var(--sans); }
.no-results { text-align:center; padding:30px; color:var(--muted); font-size:12px; font-family:var(--sans); }

::-webkit-scrollbar { width:5px; height:5px; }
::-webkit-scrollbar-track { background:var(--bg); }
::-webkit-scrollbar-thumb { background:var(--border2); border-radius:3px; }
@media(max-width:900px) { .main{grid-template-columns:1fr 1fr;} .mb-reg-grid{grid-template-columns:repeat(3,1fr);} }
@media(max-width:600px) { .main{grid-template-columns:1fr;} .span2{grid-column:1;} }
</style>
</head>
<body>
<div class="app">

<header class="header">
  <div>
    <div class="header-title">WABTEC 16V250 &mdash; MULTI-ENGINE SIMULATOR</div>
    <div class="header-sub" id="hdr-sub">Connecting to server&hellip;</div>
  </div>
  <div style="display:flex;align-items:center;gap:8px">
    <span class="conn-dot" id="conn-dot"></span>
    <span style="font-size:10px;color:var(--muted2)" id="conn-label">OFFLINE</span>
  </div>
</header>

<div class="eng-tabs" id="eng-tabs"></div>
<div id="eng-panels"></div>

</div>

<!-- ── Fault picker modal ───────────────────────────────────────────────────── -->
<div class="modal-backdrop" id="fault-modal" onclick="closeFaultModal(event)">
  <div class="modal" onclick="event.stopPropagation()">
    <div class="modal-header">
      <div>
        <div class="modal-title">&#9888; Fault Injection — <span id="modal-eng-name">ENGINE-01</span></div>
      </div>
      <button class="modal-close" onclick="closeFaultModal()">&times;</button>
    </div>
    <div class="modal-search-bar">
      <input class="modal-search" id="fault-search" placeholder="Search faults by code or name&hellip;"
             oninput="renderFaultRows()">
      <div class="modal-filter-btns">
        <button class="filter-btn active-all" id="filter-all"  onclick="setFilter('all')">ALL</button>
        <button class="filter-btn"            id="filter-warn" onclick="setFilter('warn')">WARN</button>
        <button class="filter-btn"            id="filter-crit" onclick="setFilter('crit')">CRIT</button>
      </div>
    </div>
    <div class="modal-body" id="fault-modal-body"></div>
    <div class="modal-footer">
      <span class="modal-footer-info" id="modal-footer-info"></span>
      <button class="btn btn-clear" onclick="clearAllFaultsFromModal()">&#10005; CLEAR ALL FAULTS</button>
    </div>
  </div>
</div>

<script>
'use strict';

// ── Global state ──────────────────────────────────────────────────────────────
const state = {
  engines: {},       // id -> true (panel built)
  snapshots: {},     // id -> latest snapshot
  activeId: null,
  logLines: {},      // id -> [{msg,type,ts}]
  faultCatalog: [],  // InjectableFaultDef[]
  modalEngineId: null,
  faultFilter: 'all',
};

// ── Bootstrap — fetch fault catalog once ──────────────────────────────────────
async function init() {
  try {
    const r = await fetch('/api/faults');
    state.faultCatalog = await r.json();
  } catch(e) {
    console.warn('Could not load fault catalog:', e);
  }
  poll();
  setInterval(poll, 300);
}

// ── Build UI for a newly discovered engine ────────────────────────────────────
function buildEnginePanel(id, name, modbusPort) {
  state.logLines[id] = [];

  const tab = document.createElement('div');
  tab.className = 'eng-tab';
  tab.id = `tab-${id}`;
  tab.innerHTML = `${name}<span class="tab-badge" id="badge-${id}"></span>`;
  tab.onclick = () => selectEngine(id);
  document.getElementById('eng-tabs').appendChild(tab);

  const panel = document.createElement('div');
  panel.className = 'eng-panel';
  panel.id = `panel-${id}`;
  panel.innerHTML = `
<div class="main">
  <div class="card controls">
    <button class="btn btn-start"  id="btn-start-${id}" onclick="cmd(${id},'start')">&#9654; START</button>
    <button class="btn btn-stop"   id="btn-stop-${id}"  onclick="cmd(${id},'stop')" disabled>&#9632; STOP</button>
    <button class="btn btn-estop"                        onclick="cmd(${id},'estop')">&#9889; E-STOP</button>
    <button class="btn btn-fault"                        onclick="openFaultModal(${id})">&#9888; INJECT FAULT&hellip;</button>
    <button class="btn btn-clear"                        onclick="cmd(${id},'clearfaults')">&#10005; CLEAR FAULTS</button>
    <span class="status-pill pill-stopped" id="pill-${id}" style="margin-left:4px">
      <span class="dot"></span><span id="pill-txt-${id}">STOPPED</span>
    </span>
    <div class="load-group">
      <span class="load-label">LOAD</span>
      <input type="range" min="0" max="100" value="0" id="load-${id}"
             oninput="setLoad(${id},this.value)">
      <span class="load-val" id="loadv-${id}">0%</span>
    </div>
  </div>

  <div class="card"><div class="card-title">Power &amp; Speed</div>
    <div class="gauge-grid">
      ${g(`rpm-${id}`,'RPM','Speed')}${g(`kw-${id}`,'kW','Output')}${g(`tq-${id}`,'kN·m','Torque')}
    </div>
  </div>

  <div class="card"><div class="card-title">Temperatures</div>
    <div class="gauge-grid">
      ${g(`egt-${id}`,'°C','Exh. Gas')}${g(`cwt-${id}`,'°C','Coolant')}${g(`oil-${id}`,'°C','Oil')}
    </div>
  </div>

  <div class="card"><div class="card-title">Fluids &amp; Pressure</div>
    <div class="gauge-grid">
      ${g(`op-${id}`,'kPa','Oil Press.')}${g(`bp-${id}`,'kPa','Boost')}${g(`fc-${id}`,'L/h','Fuel Flow')}
    </div>
  </div>

  <div class="card"><div class="card-title">Electrical &amp; Aux</div>
    <div class="gauge-grid">
      ${g(`vbat-${id}`,'V','Battery')}${g(`alt-${id}`,'V','Alternator')}${g(`hr-${id}`,'hrs','Run Hours')}
    </div>
  </div>

  <div class="card span2"><div class="card-title">Active Fault Codes</div>
    <div class="fault-list" id="faults-${id}"><span class="fault-none">No active faults</span></div>
  </div>

  <div class="card span3">
    <div class="card-title">Cylinders &mdash; Bank A: A1&ndash;A8 &middot; Bank B: B1&ndash;B8
      <span style="float:right;font-family:var(--sans)">Modbus TCP: port <strong style="color:var(--blue)">${modbusPort}</strong> &nbsp;|&nbsp; Slave ID 01</span>
    </div>
    <div class="stab-wrap" id="stab-${id}">
      <span class="stab-label">STABILIZING</span>
      <div class="stab-track"><div class="stab-fill" id="stabf-${id}" style="width:100%"></div></div>
    </div>
    <div class="cyl-grid" id="cyls-${id}"></div>
  </div>

  <div class="card span3">
    <div class="card-title">Modbus Register Map (FC03 Holding Registers)</div>
    <div class="mb-reg-grid" id="mbregs-${id}"></div>
    <div class="mb-cmd-bar">
      <span class="mb-cmd-label">FC06 WRITE:</span>
      <span class="mb-cmd-label">Reg</span>
      <input class="mb-input" id="mbreg-${id}" value="0001" maxlength="6">
      <span class="mb-cmd-label">Value</span>
      <input class="mb-input" id="mbval-${id}" value="0001" maxlength="6">
      <button class="btn" onclick="mbWrite(${id})">WRITE FC06</button>
      <button class="btn" onclick="mbRead(${id})">READ FC03</button>
      <span class="mb-cmd-label" style="color:var(--muted);font-size:9px;margin-left:4px">
        0001: 0001=start 0000=stop FFFF=estop &nbsp;|&nbsp; 0004: load×10 &nbsp;|&nbsp; 000F: 0000=clr faults
      </span>
    </div>
    <div class="mb-log" id="mblog-${id}"></div>
  </div>
</div>`;
  document.getElementById('eng-panels').appendChild(panel);
}

function g(id, unit, label) {
  return `<div class="gauge">
    <div class="gauge-val g-ok" id="g-${id}">—</div>
    <div class="gauge-unit">${unit}</div>
    <div class="gauge-bar"><div class="gauge-fill f-ok" id="b-${id}" style="width:0%"></div></div>
    <div class="gauge-label">${label}</div>
  </div>`;
}

// ── Tab selection ─────────────────────────────────────────────────────────────
function selectEngine(id) {
  state.activeId = id;
  document.querySelectorAll('.eng-tab').forEach(t => t.classList.remove('active'));
  document.querySelectorAll('.eng-panel').forEach(p => p.classList.remove('active'));
  document.getElementById(`tab-${id}`)?.classList.add('active');
  document.getElementById(`panel-${id}`)?.classList.add('active');
}

// ── Commands ──────────────────────────────────────────────────────────────────
async function cmd(id, action) {
  try {
    await fetch(`/api/engine/${id}/${action}`, { method:'POST' });
  } catch(e) { log(id, `[ERR] ${action} failed: ${e.message}`, 'err'); }
}

async function setLoad(id, val) {
  document.getElementById(`loadv-${id}`).textContent = val + '%';
  try { await fetch(`/api/engine/${id}/load?pct=${val}`, { method:'POST' }); } catch {}
}

// ── Fault modal ───────────────────────────────────────────────────────────────
function openFaultModal(engineId) {
  state.modalEngineId = engineId;
  state.faultFilter = 'all';
  document.getElementById('fault-search').value = '';
  document.getElementById('modal-eng-name').textContent =
    state.snapshots[engineId]?.engineName ?? `ENGINE-${engineId}`;
  setFilter('all');
  document.getElementById('fault-modal').classList.add('open');
  document.getElementById('fault-search').focus();
}

function closeFaultModal(event) {
  if (event && event.target !== document.getElementById('fault-modal')) return;
  document.getElementById('fault-modal').classList.remove('open');
}

function setFilter(f) {
  state.faultFilter = f;
  ['all','warn','crit'].forEach(k => {
    document.getElementById(`filter-${k}`)?.classList.remove('active-all','active-warn','active-crit');
  });
  document.getElementById(`filter-${f}`)?.classList.add(`active-${f}`);
  renderFaultRows();
}

function renderFaultRows() {
  const id       = state.modalEngineId;
  const snap     = state.snapshots[id];
  const activeCodes = new Set((snap?.activeFaults ?? []).map(f => f.code));
  const search   = (document.getElementById('fault-search')?.value ?? '').toLowerCase();
  const filter   = state.faultFilter;

  let catalog = state.faultCatalog;
  if (filter === 'warn') catalog = catalog.filter(f => f.severityInt === 0);
  if (filter === 'crit') catalog = catalog.filter(f => f.severityInt === 1);
  if (search) catalog = catalog.filter(f =>
    f.code.toLowerCase().includes(search) ||
    f.name.toLowerCase().includes(search) ||
    f.description.toLowerCase().includes(search));

  const body = document.getElementById('fault-modal-body');
  const footer = document.getElementById('modal-footer-info');

  if (!catalog.length) {
    body.innerHTML = '<div class="no-results">No faults match your filter.</div>';
    footer.textContent = '';
    return;
  }

  const activeCount = activeCodes.size;
  footer.textContent = activeCount
    ? `${activeCount} fault${activeCount!==1?'s':''} currently active on ${snap?.engineName ?? 'engine'}`
    : `No active faults on ${snap?.engineName ?? 'engine'}`;

  body.innerHTML = catalog.map(f => {
    const isActive = activeCodes.has(f.code);
    const sevClass = f.severityInt === 1 ? 'tag-crit' : 'tag-warn';
    const sevLabel = f.severityInt === 1 ? 'CRITICAL' : 'WARNING';
    return `
    <div class="fault-row${isActive?' active-fault':''}" id="row-${f.code}">
      <div>
        <div class="fault-row-code">${f.code}</div>
      </div>
      <div>
        <div class="fault-row-name">${f.name}</div>
        <div class="fault-row-desc">${f.description}</div>
        <div class="fault-row-meta">
          <span class="fault-tag ${sevClass}">${sevLabel}</span>
          ${f.tripsEngine
            ? '<span class="fault-tag tag-trips">TRIPS ENGINE</span>'
            : '<span class="fault-tag tag-nocrit">NO TRIP</span>'}
          ${f.flagsCylinder ? '<span class="fault-tag tag-crit">FLAGS CYL</span>' : ''}
        </div>
      </div>
      <div class="fault-row-actions">
        ${isActive ? `<span class="active-badge">&#9679; ACTIVE</span>` : ''}
        <button class="inject-btn" id="inject-btn-${f.code}"
          onclick="injectSpecific('${f.code}')"
          ${isActive?'disabled':''}>
          ${isActive ? 'INJECTED' : '+ INJECT'}
        </button>
        ${isActive
          ? `<button class="remove-btn" onclick="clearSpecific('${f.code}')">CLEAR</button>`
          : ''}
      </div>
    </div>`;
  }).join('');
}

async function injectSpecific(code) {
  const id = state.modalEngineId;
  if (id === null) return;
  try {
    const r = await fetch(`/api/engine/${id}/fault/${code}`, { method:'POST' });
    const body = await r.json();
    log(id, `[FAULT] ${body.message}`, r.ok ? 'err' : 'err');
  } catch(e) { log(id, `[ERR] Inject failed: ${e.message}`, 'err'); }
}

async function clearSpecific(code) {
  const id = state.modalEngineId;
  if (id === null) return;
  try {
    const r = await fetch(`/api/engine/${id}/fault/${code}`, { method:'DELETE' });
    const body = await r.json();
    log(id, `[SYS] ${body.message}`, 'sys');
  } catch(e) { log(id, `[ERR] Clear failed: ${e.message}`, 'err'); }
}

async function clearAllFaultsFromModal() {
  const id = state.modalEngineId;
  if (id === null) return;
  try {
    await fetch(`/api/engine/${id}/clearfaults`, { method:'POST' });
    log(id, '[SYS] All faults cleared', 'sys');
  } catch(e) { log(id, `[ERR] ${e.message}`, 'err'); }
}

// ── Modbus manual write/read via REST proxy ───────────────────────────────────
async function mbWrite(id) {
  const reg = document.getElementById(`mbreg-${id}`).value.toUpperCase().replace(/[^0-9A-F]/g,'');
  const val = document.getElementById(`mbval-${id}`).value.toUpperCase().replace(/[^0-9A-F]/g,'');
  const regN = parseInt(reg,16), valN = parseInt(val,16);
  if (isNaN(regN)||isNaN(valN)) { log(id,'[ERR] Invalid hex value','err'); return; }
  log(id,`[TX] 01 06 00 ${reg.padStart(4,'0')} ${val.padStart(4,'0')} [CRC16]`,'tx');
  try {
    await fetch(`/api/engine/${id}/register/${regN}?value=${valN}`, { method:'PUT' });
    setTimeout(()=>log(id,`[RX] 01 06 00 ${reg.padStart(4,'0')} ${val.padStart(4,'0')} [CRC16] — ACK`,'resp'),40);
  } catch(e) { log(id,`[ERR] Write failed: ${e.message}`,'err'); }
}

async function mbRead(id) {
  log(id,'[TX] 01 03 00 00 00 12 [CRC16]','tx');
  try {
    const r = await fetch(`/api/engine/${id}/registers`);
    const regs = await r.json();
    const vals = regs.map(v => v.toString(16).padStart(4,'0').toUpperCase()).join(' ');
    log(id,`[RX] 01 03 24 ${vals} [CRC16]`,'resp');
  } catch(e) { log(id,`[ERR] Read failed: ${e.message}`,'err'); }
}

// ── Gauge renderer ────────────────────────────────────────────────────────────
function gauge(id, val, visible, minV, maxV, wPct, cPct, low=false) {
  const el  = document.getElementById('g-'+id);
  const bar = document.getElementById('b-'+id);
  if (!el||!bar) return;
  if (!visible||val===null||val===undefined) {
    el.textContent='—'; el.className='gauge-val g-ok';
    bar.style.width='0%'; bar.className='gauge-fill f-ok'; return;
  }
  const pct = Math.min(100,Math.max(0,(val-minV)/(maxV-minV)*100));
  let cls='g-ok',fcls='f-ok';
  if (low)  { if(pct<=cPct){cls='g-crit';fcls='f-crit';}else if(pct<=wPct){cls='g-warn';fcls='f-warn';} }
  else      { if(pct>=cPct){cls='g-crit';fcls='f-crit';}else if(pct>=wPct){cls='g-warn';fcls='f-warn';} }
  el.textContent = typeof val==='number' ? (val%1===0?val:val.toFixed(1)) : val;
  el.className = 'gauge-val '+cls;
  bar.style.width = pct+'%';
  bar.className = 'gauge-fill '+fcls;
}

// ── Update engine panel from snapshot ─────────────────────────────────────────
const CYL_NAMES   = ['off','warm','ok','fault'];
const STATUS_NAMES= ['stopped','starting','running','stopping','fault','estop'];

function updatePanel(snap) {
  const id  = snap.engineId;
  state.snapshots[id] = snap;
  const st  = STATUS_NAMES[snap.status] ?? 'stopped';
  const run = st === 'running';
  const show= run || st==='starting'||st==='stopping'||st==='fault';

  document.getElementById(`pill-${id}`)?.setAttribute('class', `status-pill pill-${st}`);
  const ptxt = document.getElementById(`pill-txt-${id}`);
  if (ptxt) ptxt.textContent = st.toUpperCase();
  const badge = document.getElementById(`badge-${id}`);
  if (badge) badge.className = `tab-badge ${st}`;

  document.getElementById(`btn-start-${id}`).disabled = !['stopped','fault','estop'].includes(st);
  document.getElementById(`btn-stop-${id}`).disabled  = st !== 'running';

  const slider = document.getElementById(`load-${id}`);
  if (slider && parseInt(slider.value) !== snap.loadPercent) {
    slider.value = snap.loadPercent;
    const lv = document.getElementById(`loadv-${id}`);
    if (lv) lv.textContent = snap.loadPercent + '%';
  }

  gauge(`rpm-${id}`, snap.rpm,           true,     0,  1200, 75, 92);
  gauge(`kw-${id}`,  snap.powerKw,       run,      0,  4500, 70, 90);
  gauge(`tq-${id}`,  snap.torqueKnm,     run,      0,  55,   70, 90);
  gauge(`egt-${id}`, snap.exhaustTempC,  show,   200,  700,  70, 88);
  gauge(`cwt-${id}`, snap.coolantTempC,  show,    20,  120,  65, 88);
  gauge(`oil-${id}`, snap.oilTempC,      show,    20,  130,  65, 88);
  gauge(`op-${id}`,  snap.oilPressKpa,   show,     0,  700,  40, 20, true);
  gauge(`bp-${id}`,  snap.boostPressKpa, run,      0,  450,  70, 88);
  gauge(`fc-${id}`,  snap.fuelFlowLph,   run,      0, 1200,  70, 90);
  gauge(`vbat-${id}`,snap.batteryV,      true,    18,   32,  35, 20, true);
  gauge(`alt-${id}`, snap.alternatorV,   run,      0,   32,  20, 10, true);
  gauge(`hr-${id}`,  snap.runHours,      true,     0, 9999,  90, 99);

  const sw = document.getElementById(`stab-${id}`);
  const sf = document.getElementById(`stabf-${id}`);
  if (sw && sf) {
    if (snap.stabilizeTimer > 0) {
      sw.classList.add('vis');
      sf.style.width = ((snap.stabilizeTimer / snap.stabilizeHold) * 100).toFixed(1) + '%';
    } else sw.classList.remove('vis');
  }

  const cylEl = document.getElementById(`cyls-${id}`);
  if (cylEl && snap.cylinderStatus) {
    cylEl.innerHTML = snap.cylinderStatus.map((c,i) => {
      const bank = i<8?'A':'B', num = i<8?i+1:i-7;
      const name = CYL_NAMES[c] ?? 'off';
      return `<div class="cyl cyl-${name}" title="${bank}${num}: ${name}">${bank}${num}</div>`;
    }).join('');
  }

  // Fault list — injected faults get individual clear buttons; auto faults are labelled
  const fl = document.getElementById(`faults-${id}`);
  if (fl) {
    if (!snap.activeFaults?.length) {
      fl.innerHTML = '<span class="fault-none">No active faults</span>';
    } else {
      const injectedCodes = new Set(
        state.faultCatalog.map(f => f.code)
      );
      fl.innerHTML = snap.activeFaults.map(f => {
        const sevCls = f.severity === 1 ? 'fault-crit' : 'fault-warn';
        const isInjected = injectedCodes.has(f.code);
        return `<div class="fault-item ${sevCls}">
          <span>${f.code} &mdash; ${f.name}${!isInjected ? '<span class="fault-tag-auto">(auto)</span>' : ''}</span>
          ${isInjected
            ? `<button class="fault-clear-btn" onclick="clearSpecificFromPanel(${id},'${f.code}')">CLEAR</button>`
            : ''}
        </div>`;
      }).join('');
    }
  }

  const mbg = document.getElementById(`mbregs-${id}`);
  if (mbg && snap.modbusRegisters) {
    const names = ['ENG_CMD','ENG_STATUS','SPEED_RPM','LOAD_PCT','KW_OUT','TORQUE',
                   'EGT_TEMP','COOLANT_T','OIL_TEMP','OIL_PRESS','BOOST_P','FUEL_FLOW',
                   'BATT_V','ALT_V','FAULT_CODE','RUN_HRS_H','RUN_HRS_L','CYL_FLTMAP'];
    mbg.innerHTML = snap.modbusRegisters.map((v,i) =>
      `<div class="mb-reg">
        <div class="mb-addr">0x${(i+1).toString(16).padStart(4,'0').toUpperCase()}</div>
        <div class="mb-val">0x${v.toString(16).padStart(4,'0').toUpperCase()} (${v})</div>
        <div class="mb-name">${names[i]??''}</div>
      </div>`
    ).join('');
  }

  // If modal is open for this engine, refresh its rows live
  if (state.modalEngineId === id &&
      document.getElementById('fault-modal').classList.contains('open'))
    renderFaultRows();
}

// Clear fault from the main panel fault list (not the modal)
async function clearSpecificFromPanel(id, code) {
  try {
    const r = await fetch(`/api/engine/${id}/fault/${code}`, { method:'DELETE' });
    const body = await r.json();
    log(id, `[SYS] ${body.message}`, 'sys');
  } catch(e) { log(id, `[ERR] ${e.message}`, 'err'); }
}

// ── Logging ───────────────────────────────────────────────────────────────────
function log(id, msg, type) {
  if (!state.logLines[id]) state.logLines[id] = [];
  const ts = new Date().toISOString().slice(11,23);
  state.logLines[id].unshift({msg,type,ts});
  if (state.logLines[id].length > 100) state.logLines[id].pop();
  renderLog(id);
}
function renderLog(id) {
  const el = document.getElementById(`mblog-${id}`);
  if (!el) return;
  el.innerHTML = state.logLines[id].slice(0,16).map(l=>
    `<div class="log-${l.type}">[${l.ts}] ${l.msg}</div>`
  ).join('');
}

// ── Keyboard shortcut: Escape closes modal ────────────────────────────────────
document.addEventListener('keydown', e => {
  if (e.key === 'Escape') document.getElementById('fault-modal').classList.remove('open');
});

// ── Poll /api/engines ─────────────────────────────────────────────────────────
let connected = false;
async function poll() {
  try {
    const r = await fetch('/api/engines');
    if (!r.ok) throw new Error(r.statusText);
    const snaps = await r.json();

    if (!connected) {
      connected = true;
      document.getElementById('conn-dot').classList.add('ok');
      document.getElementById('conn-label').textContent = 'CONNECTED';
    }

    for (const snap of snaps) {
      if (!state.engines[snap.engineId]) {
        state.engines[snap.engineId] = true;
        buildEnginePanel(snap.engineId, snap.engineName, snap.modbusPort);
        log(snap.engineId, `[SYS] ${snap.engineName} online — Modbus TCP port ${snap.modbusPort}`, 'resp');
        if (state.activeId === null) selectEngine(snap.engineId);
      }
      updatePanel(snap);
    }

    document.getElementById('hdr-sub').textContent =
      `${snaps.length} engine${snaps.length!==1?'s':''} online — Modbus TCP slaves active`;
  } catch {
    if (connected) {
      connected = false;
      document.getElementById('conn-dot').classList.remove('ok');
      document.getElementById('conn-label').textContent = 'OFFLINE';
    }
  }
}

init();
</script>
</body>
</html>
""";
}
