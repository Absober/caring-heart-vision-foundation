(() => {
  const $ = (s, r=document) => r.querySelector(s);
  const $$ = (s, r=document) => Array.from(r.querySelectorAll(s));
  const state = { user:null, csrf:'', panel:'dashboard', cache:{} };
  const esc = (s) => String(s??'').replace(/[&<>"']/g, m => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[m]));
  async function api(path, opts={}){
    const headers = {'Content-Type':'application/json', ...(opts.headers||{})};
    if (opts.method && opts.method !== 'GET') headers['X-CSRF-Token'] = state.csrf;
    const res = await fetch(path, { ...opts, headers });
    const data = await res.json().catch(()=>({}));
    if(!res.ok || data.ok === false) throw new Error(data.message || 'Request failed');
    return data;
  }
  const fmtDate = (s)=>{ if(!s) return ''; const d=new Date(s); return isNaN(d)?s:d.toLocaleString('en-GB'); };
  const money = (n,c='TZS') => c+' '+Number(n||0).toLocaleString('en-US');

  function showMsg(id, text, ok=true){ const el=$(id); if(!el) return; el.className='form-msg show '+(ok?'ok':'err'); el.textContent=text; }
  function showNote(el, text, ok=true){ if(!el) return; el.className='form-note '+(ok?'ok':'err'); el.textContent=text; }
  function toast(msg){ alert(msg); }

  // Auth
  async function checkAuth(){
    try {
      const status = await api('/api/auth/status');
      if(!status.data.hasUsers){ $('#setupBlock').classList.remove('hidden'); $('#loginBlock').classList.add('hidden'); }
      else { $('#setupBlock').classList.add('hidden'); $('#loginBlock').classList.remove('hidden'); }
      const gh = $('#githubLoginBlock');
      if(gh){
        if(status.data.githubOAuth){ gh.classList.remove('hidden'); $('#githubRepoName').textContent = status.data.githubRepo || ''; }
        else gh.classList.add('hidden');
      }
      const me = await api('/api/auth/me');
      state.user = me.data.user; state.csrf = me.data.csrf || '';
      enterAdmin();
    } catch(e) {
      $('#loginShell').classList.remove('hidden');
      $('#adminShell').classList.remove('show');
    }
  }

  $('#setupForm').addEventListener('submit', async (e)=>{
    e.preventDefault();
    try {
      await api('/api/auth/setup',{method:'POST', body: JSON.stringify({name:$('#suName').value,email:$('#suEmail').value,password:$('#suPass').value,role:$('#suRole').value})});
      showMsg('#setupMsg','Account created. Please sign in.',true);
      $('#setupBlock').classList.add('hidden'); $('#loginBlock').classList.remove('hidden');
    } catch(err){ showMsg('#setupMsg', err.message, false); }
  });
  $('#loginForm').addEventListener('submit', async (e)=>{
    e.preventDefault();
    try {
      const r = await api('/api/auth/login',{method:'POST', body: JSON.stringify({email:$('#liEmail').value,password:$('#liPass').value})});
      state.user = r.data.user; state.csrf = r.data.csrf || '';
      enterAdmin();
    } catch(err){ showMsg('#loginMsg', err.message, false); }
  });

  // Forgot password: one-time code by email (or shown locally when email is not configured)
  function showLogin(){
    $('#forgotBlock').classList.add('hidden');
    $('#loginBlock').classList.remove('hidden');
  }
  $('#forgotLink').addEventListener('click', (e)=>{
    e.preventDefault();
    $('#fpEmail').value = $('#liEmail').value || '';
    $('#forgotConfirmWrap').classList.add('hidden');
    $('#fpRequestMsg').className = 'form-msg';
    $('#loginBlock').classList.add('hidden');
    $('#forgotBlock').classList.remove('hidden');
  });
  $('#fpBackBtn').addEventListener('click', showLogin);
  $('#forgotRequestForm').addEventListener('submit', async (e)=>{
    e.preventDefault();
    try {
      const r = await api('/api/auth/password-reset/request',{method:'POST', body: JSON.stringify({email:$('#fpEmail').value})});
      showMsg('#fpRequestMsg', r.data.message, true);
      if (r.data.localCode){
        $('#fpToken').value = r.data.localCode;
        showMsg('#fpRequestMsg', 'Email delivery is not configured. Your one-time code is shown below (local access only). / Huduma ya barua pepe haijawekwa. Msimbo wako unaonekana hapa chini.', true);
      }
      $('#forgotConfirmWrap').classList.remove('hidden');
    } catch(err){ showMsg('#fpRequestMsg', err.message, false); }
  });
  $('#forgotConfirmForm').addEventListener('submit', async (e)=>{
    e.preventDefault();
    const p1 = $('#fpNewPass').value, p2 = $('#fpConfirmPass').value;
    if (p1 !== p2){ showMsg('#fpConfirmMsg', 'Passwords do not match. / Nenosiri hazilingani.', false); return; }
    try {
      const r = await api('/api/auth/password-reset/confirm',{method:'POST', body: JSON.stringify({email:$('#fpEmail').value,token:$('#fpToken').value,new_password:p1})});
      $('#liEmail').value = $('#fpEmail').value;
      $('#liPass').value = '';
      $('#fpNewPass').value = ''; $('#fpConfirmPass').value = ''; $('#fpToken').value = '';
      $('#forgotConfirmWrap').classList.add('hidden');
      showLogin();
      showMsg('#loginMsg', r.data.message, true);
    } catch(err){ showMsg('#fpConfirmMsg', err.message, false); }
  });
  $('#logoutBtn').addEventListener('click', async ()=>{ try{ await api('/api/auth/logout',{method:'POST', body:'{}'});}catch(e){} location.reload(); });

  function enterAdmin(){
    $('#loginShell').classList.add('hidden');
    $('#adminShell').classList.add('show');
    $('#adminUserLabel').textContent = `${state.user.name} (${state.user.role})`;
    if (state.user.role !== 'founder') { $('#panel-users').querySelector('#userFormWrap').classList.add('hidden'); }
    loadPanel('dashboard');
  }

  // Nav (grouped sidebar + collapsible drawer on small screens)
  function closeNav(){ $('#adminShell').classList.remove('nav-open'); $('#adminBackdrop').classList.remove('show'); $('#adminNavToggle').setAttribute('aria-expanded','false'); }
  function toggleNav(){
    const open = $('#adminShell').classList.toggle('nav-open');
    $('#adminBackdrop').classList.toggle('show', open);
    $('#adminNavToggle').setAttribute('aria-expanded', open ? 'true' : 'false');
  }
  $('#adminNavToggle').addEventListener('click', toggleNav);
  $('#adminBackdrop').addEventListener('click', closeNav);
  document.addEventListener('keydown', e => { if(e.key === 'Escape') closeNav(); });
  $$('#adminNav button[data-panel]').forEach(btn => btn.addEventListener('click', () => { closeNav(); loadPanel(btn.dataset.panel); }));
  $('#refreshBtn').addEventListener('click', () => loadPanel(state.panel, true));

  function loadPanel(name, force){
    state.panel = name;
    $$('#adminNav button[data-panel]').forEach(b => b.classList.toggle('active', b.dataset.panel===name));
    $$('.panel').forEach(p => p.classList.toggle('show', p.id === 'panel-'+name));
    const titles = {dashboard:'Overview',programs:'Programs',projects:'Projects',donations:'Donations',volunteers:'Volunteers',partnerships:'Partnerships',events:'Events',news:'News',stories:'Stories',media:'Media',impact:'Impact Stats',leadership:'Leadership',products:'Store / Products',orders:'Orders',reports:'Reports',contacts:'Contact Messages',newsletter:'Newsletter',settings:'Settings',users:'Users',audit:'Audit Logs'};
    $('#panelTitle').textContent = titles[name] || name;
    const loaders = {dashboard:loadDashboard,programs:loadPrograms,projects:loadProjects,donations:loadDonations,volunteers:loadVolunteers,partnerships:loadPartnerships,events:loadEvents,news:loadNews,stories:loadStories,media:loadMedia,impact:loadImpact,leadership:loadLeadership,products:loadProducts,orders:loadOrders,reports:loadReports,contacts:loadContacts,newsletter:loadNewsletter,settings:loadSettings,users:loadUsers,audit:loadAudit};
    if(loaders[name]) loaders[name]();
  }

  async function loadDashboard(){
    const r = await api('/api/admin/stats'); const s = r.data;
    const cards = [
      ['Projects', s.projects], ['Active Projects', s.activeProjects], ['Completed', s.completedProjects],
      ['Volunteers', s.volunteers], ['Pending Volunteers', s.pendingVolunteers],
      ['Donations', s.donations], ['Pending Donations', s.pendingDonations], ['Verified Donations', s.verifiedDonations],
      ['Upcoming Events', s.upcomingEvents], ['New Messages', s.contactMessages],
      ['Orders', s.orders], ['Pending Orders', s.pendingOrders], ['Newsletter', s.newsletter], ['Partnerships', s.partnerships], ['Programs', s.programs]
    ];
    $('#statsGrid').innerHTML = cards.map(([k,v])=>`<div class="stat-card"><div class="k">${esc(k)}</div><div class="v">${esc(v)}</div></div>`).join('');
  }

  // Generic helpers
  function formHtml(id, fields, values={}, submitLabel='Save'){
    return `<form id="${id}" class="admin-form"><div class="full form-panel-head"><h3>${esc(submitLabel)}</h3><button type="button" class="btn-xs" data-cancel>Close</button></div>${fields.map(f=>{
      const val = values[f.name] ?? (f.default ?? '');
      if(f.type==='textarea') return `<div class="${f.full?'full':''}"><label>${esc(f.label)}</label><textarea name="${esc(f.name)}">${esc(val)}</textarea></div>`;
      if(f.type==='select') return `<div class="${f.full?'full':''}"><label>${esc(f.label)}</label><select name="${esc(f.name)}">${f.options.map(o=>`<option value="${esc(o.value)}" ${String(val)===String(o.value)?'selected':''}>${esc(o.label)}</option>`).join('')}</select></div>`;
      return `<div class="${f.full?'full':''}"><label>${esc(f.label)}</label><input name="${esc(f.name)}" type="${f.type||'text'}" value="${esc(val)}" ${f.step?`step="${f.step}"`:''} ${f.min?`min="${f.min}"`:''}></div>`;
    }).join('')}<div class="full form-actions"><div class="form-action-buttons"><button class="btn btn-primary" type="submit">${esc(submitLabel)}</button><button type="button" class="btn btn-outline" data-cancel>Cancel</button></div><span class="form-note"></span></div></form>`;
  }
  function bindForm(formId, onSubmit){
    const f = document.getElementById(formId); if(!f) return;
    f.addEventListener('submit', async (e)=>{ e.preventDefault(); const fd = new FormData(f); const obj={}; fd.forEach((v,k)=>obj[k]=v); const note=f.querySelector('.form-note');
      try{ await onSubmit(obj); showNote(note, 'Saved.', true); } catch(err){ if(note) showNote(note, err.message, false); else toast(err.message); }
    });
    $$('[data-cancel]', f).forEach(btn => btn.addEventListener('click', ()=>{ f.parentElement.innerHTML=''; }));
  }
  function statusSel(id, current, options, endpoint, reload){
    return `<select class="status-select" data-status data-endpoint="${esc(endpoint)}" data-id="${id}">${options.map(o=>`<option value="${o}" ${o===current?'selected':''}>${o}</option>`).join('')}</select>`;
  }
  function bindStatusSelects(reload){
    $$('[data-status]').forEach(sel => sel.addEventListener('change', async ()=>{
      try { await api(sel.dataset.endpoint.replace('{id}', sel.dataset.id), {method:'POST', body: JSON.stringify({status: sel.value})}); reload(); }
      catch(e){ toast(e.message); }
    }));
  }
  function actionsHtml(id, editFn, delEndpoint, reload, extra=''){
    const primaryExtra = extra.replace(/class="btn-xs"/g, 'class="btn-xs primary"');
    return `<div class="inline-actions">${primaryExtra}<button class="btn-xs" data-edit="${id}">Edit</button><button class="btn-xs danger" data-del="${id}" data-endpoint="${esc(delEndpoint)}">Delete</button></div>`;
  }
  function bindActions(reload, onEdit){
    $$('[data-del]').forEach(btn => btn.addEventListener('click', async ()=>{
      if(!confirm('Delete this item?')) return;
      try { await api(btn.dataset.endpoint.replace('{id}', btn.dataset.del), {method:'DELETE', body:'{}'}); reload(); } catch(e){ toast(e.message); }
    }));
    $$('[data-edit]').forEach(btn => btn.addEventListener('click', ()=> onEdit(Number(btn.dataset.edit))));
  }
  // expose for inline usage
  window.ADM = { reload: ()=>loadPanel(state.panel,true) };
  // PROGRAMS
  const programFields = [
    {name:'title_en',label:'Title (EN)'},{name:'title_sw',label:'Title (SW)'},
    {name:'slug',label:'Slug (e.g. orphan-support)'},{name:'status',label:'Status',type:'select',options:[{value:'published',label:'published'},{value:'draft',label:'draft'},{value:'archived',label:'archived'}]},
    {name:'sort_order',label:'Sort order',type:'number'},{name:'image_url',label:'Image URL',full:true},
    {name:'summary_en',label:'Summary (EN)',type:'textarea',full:true},{name:'summary_sw',label:'Summary (SW)',type:'textarea',full:true},
    {name:'description_en',label:'Description (EN)',type:'textarea',full:true},{name:'description_sw',label:'Description (SW)',type:'textarea',full:true},
    {name:'objectives_en',label:'Objectives (EN)',type:'textarea'},{name:'objectives_sw',label:'Objectives (SW)',type:'textarea'},
    {name:'target_en',label:'Target beneficiaries (EN)',type:'textarea'},{name:'target_sw',label:'Target beneficiaries (SW)',type:'textarea'},
    {name:'activities_en',label:'Activities (EN)',type:'textarea'},{name:'activities_sw',label:'Activities (SW)',type:'textarea'},
  ];
  async function loadPrograms(){
    const r = await api('/api/admin/programs'); const items=r.data||[]; state.cache.programs=items;
    $('#programsTable').innerHTML = items.map(p=>`<tr><td>${esc(p.title_en)}</td><td><span class="status status-${esc(p.status)}">${esc(p.status)}</span></td><td>${esc(p.sort_order)}</td><td>${actionsHtml(p.id,null,'/api/admin/programs/{id}',loadPrograms)}</td></tr>`).join('') || '<tr><td colspan="4">No programs.</td></tr>';
    bindActions(loadPrograms, (id)=>openProgramForm(items.find(x=>x.id===id)));
  }
  function openProgramForm(item){ $('#programFormWrap').innerHTML = formHtml('programForm', programFields, item||{}, item?'Update Program':'Create Program');
    bindForm('programForm', async (obj)=>{ if(item) await api('/api/admin/programs/'+item.id,{method:'PUT',body:JSON.stringify(obj)}); else await api('/api/admin/programs',{method:'POST',body:JSON.stringify(obj)}); $('#programFormWrap').innerHTML=''; loadPrograms(); });
  }
  $('#newProgramBtn').addEventListener('click', ()=>openProgramForm(null));

  // PROJECTS
  const projectFields = [
    {name:'title_en',label:'Title (EN)'},{name:'title_sw',label:'Title (SW)'},
    {name:'category',label:'Category',type:'select',options:['general','outreach','children','disability','education','humanitarian'].map(v=>({value:v,label:v}))},
    {name:'status',label:'Status',type:'select',options:['planned','ongoing','completed'].map(v=>({value:v,label:v}))},
    {name:'location',label:'Location'},{name:'image_url',label:'Image URL'},
    {name:'start_date',label:'Start date (YYYY-MM-DD)'},{name:'end_date',label:'End date (YYYY-MM-DD)'},
    {name:'budget_amount',label:'Budget amount',type:'number',step:'0.01'},{name:'budget_currency',label:'Currency',default:'TZS'},
    {name:'budget_public',label:'Budget public (1=yes,0=no)',type:'number'},{name:'report_url',label:'Report URL'},
    {name:'summary_en',label:'Summary (EN)',type:'textarea',full:true},{name:'summary_sw',label:'Summary (SW)',type:'textarea',full:true},
    {name:'description_en',label:'Description (EN)',type:'textarea',full:true},{name:'description_sw',label:'Description (SW)',type:'textarea',full:true},
    {name:'outcomes_en',label:'Outcomes (EN)',type:'textarea'},{name:'outcomes_sw',label:'Outcomes (SW)',type:'textarea'},
  ];
  async function loadProjects(){ const r=await api('/api/admin/projects'); const items=r.data||[]; state.cache.projects=items;
    $('#projectsTable').innerHTML = items.map(p=>`<tr><td>${esc(p.title_en)}</td><td><span class="status status-${esc(p.status)}">${esc(p.status)}</span></td><td>${esc(p.category)}</td><td>${esc(p.location)}</td><td>${actionsHtml(p.id,null,'/api/admin/projects/{id}',loadProjects)}</td></tr>`).join('') || '<tr><td colspan="5">No projects.</td></tr>';
    bindActions(loadProjects,(id)=>openProjectForm(items.find(x=>x.id===id)));
  }
  function openProjectForm(item){ $('#projectFormWrap').innerHTML=formHtml('projectForm',projectFields,item||{},item?'Update Project':'Create Project'); bindForm('projectForm', async (obj)=>{ if(item) await api('/api/admin/projects/'+item.id,{method:'PUT',body:JSON.stringify(obj)}); else await api('/api/admin/projects',{method:'POST',body:JSON.stringify(obj)}); $('#projectFormWrap').innerHTML=''; loadProjects(); }); }
  $('#newProjectBtn').addEventListener('click', ()=>openProjectForm(null));

  // EVENTS
  const eventFields = [
    {name:'title_en',label:'Title (EN)'},{name:'title_sw',label:'Title (SW)'},
    {name:'category',label:'Category',type:'select',options:['event','campaign','fundraiser','outreach'].map(v=>({value:v,label:v}))},
    {name:'status',label:'Status',type:'select',options:['upcoming','ongoing','completed','cancelled','draft'].map(v=>({value:v,label:v}))},
    {name:'location',label:'Location'},{name:'image_url',label:'Image URL'},
    {name:'event_date',label:'Start date (YYYY-MM-DD)'},{name:'end_date',label:'End date (YYYY-MM-DD)'},
    {name:'capacity',label:'Capacity',type:'number'},
    {name:'description_en',label:'Description (EN)',type:'textarea',full:true},{name:'description_sw',label:'Description (SW)',type:'textarea',full:true},
  ];
  async function loadEvents(){ const r=await api('/api/admin/events'); const items=r.data||[];
    $('#eventsTable').innerHTML = items.map(ev=>`<tr><td>${esc(ev.title_en)}</td><td>${esc(ev.event_date||'')}</td><td><span class="status status-${esc(ev.status)}">${esc(ev.status)}</span></td><td>${esc(ev.location)}</td><td>${actionsHtml(ev.id,null,'/api/admin/events/{id}',loadEvents, `<button class="btn-xs" data-reg="${ev.id}">Registrations</button>`)}</td></tr>`).join('') || '<tr><td colspan="5">No events.</td></tr>';
    bindActions(loadEvents,(id)=>openEventForm(items.find(x=>x.id===id)));
    $$('[data-reg]').forEach(btn=>btn.addEventListener('click', async ()=>{ const r=await api('/api/admin/events/'+btn.dataset.reg+'/registrations'); const rows=r.data||[]; alert(rows.length? rows.map(x=>`${x.full_name} - ${x.email||x.phone} (${x.created_at})`).join('\n') : 'No registrations yet.'); }));
  }
  function openEventForm(item){ $('#eventFormWrap').innerHTML=formHtml('eventForm',eventFields,item||{},item?'Update Event':'Create Event'); bindForm('eventForm', async (obj)=>{ if(item) await api('/api/admin/events/'+item.id,{method:'PUT',body:JSON.stringify(obj)}); else await api('/api/admin/events',{method:'POST',body:JSON.stringify(obj)}); $('#eventFormWrap').innerHTML=''; loadEvents(); }); }
  $('#newEventBtn').addEventListener('click', ()=>openEventForm(null));

  // NEWS
  const newsFields = [
    {name:'title_en',label:'Title (EN)'},{name:'title_sw',label:'Title (SW)'},
    {name:'category',label:'Category',type:'select',options:['news','announcement','press'].map(v=>({value:v,label:v}))},
    {name:'status',label:'Status',type:'select',options:['published','draft','archived'].map(v=>({value:v,label:v}))},
    {name:'image_url',label:'Image URL'},{name:'published_at',label:'Publish date (YYYY-MM-DD)'},
    {name:'summary_en',label:'Summary (EN)',type:'textarea',full:true},{name:'summary_sw',label:'Summary (SW)',type:'textarea',full:true},
    {name:'body_en',label:'Body (EN)',type:'textarea',full:true},{name:'body_sw',label:'Body (SW)',type:'textarea',full:true},
  ];
  async function loadNews(){ const r=await api('/api/admin/news'); const items=r.data||[];
    $('#newsTable').innerHTML = items.map(n=>`<tr><td>${esc(n.title_en)}</td><td>${esc(n.category)}</td><td><span class="status status-${esc(n.status)}">${esc(n.status)}</span></td><td>${esc(n.published_at||n.created_at)}</td><td>${actionsHtml(n.id,null,'/api/admin/news/{id}',loadNews)}</td></tr>`).join('') || '<tr><td colspan="5">No news.</td></tr>';
    bindActions(loadNews,(id)=>openNewsForm(items.find(x=>x.id===id)));
  }
  function openNewsForm(item){ $('#newsFormWrap').innerHTML=formHtml('newsForm',newsFields,item||{},item?'Update News':'Create News'); bindForm('newsForm', async (obj)=>{ if(item) await api('/api/admin/news/'+item.id,{method:'PUT',body:JSON.stringify(obj)}); else await api('/api/admin/news',{method:'POST',body:JSON.stringify(obj)}); $('#newsFormWrap').innerHTML=''; loadNews(); }); }
  $('#newNewsBtn').addEventListener('click', ()=>openNewsForm(null));

  // PRODUCTS
  const productFields = [
    {name:'name_en',label:'Name (EN)'},{name:'name_sw',label:'Name (SW)'},
    {name:'price',label:'Price (TZS)',type:'number',step:'0.01'},{name:'currency',label:'Currency',default:'TZS'},
    {name:'category',label:'Category'},{name:'availability',label:'Availability',type:'select',options:['in_stock','out_of_stock','hidden'].map(v=>({value:v,label:v}))},
    {name:'image_url',label:'Image URL',full:true},
    {name:'description_en',label:'Description (EN)',type:'textarea',full:true},{name:'description_sw',label:'Description (SW)',type:'textarea',full:true},
  ];
  async function loadProducts(){ const r=await api('/api/admin/products'); const items=r.data||[];
    $('#productsTable').innerHTML = items.map(p=>`<tr><td>${esc(p.name_en)}</td><td>${esc(money(p.price,p.currency||'TZS'))}</td><td><span class="status status-${esc(p.availability)}">${esc(p.availability)}</span></td><td>${actionsHtml(p.id,null,'/api/admin/products/{id}',loadProducts)}</td></tr>`).join('') || '<tr><td colspan="4">No products.</td></tr>';
    bindActions(loadProducts,(id)=>openProductForm(items.find(x=>x.id===id)));
  }
  function openProductForm(item){ $('#productFormWrap').innerHTML=formHtml('productForm',productFields,item||{},item?'Update Product':'Create Product'); bindForm('productForm', async (obj)=>{ if(item) await api('/api/admin/products/'+item.id,{method:'PUT',body:JSON.stringify(obj)}); else await api('/api/admin/products',{method:'POST',body:JSON.stringify(obj)}); $('#productFormWrap').innerHTML=''; loadProducts(); }); }
  $('#newProductBtn').addEventListener('click', ()=>openProductForm(null));

  // DONATIONS
  async function loadDonations(){ const r=await api('/api/admin/donations'); const items=r.data||[];
    $('#donationsTable').innerHTML = items.map(d=>`<tr><td>${esc(d.reference)}</td><td><strong>${esc(d.donor_name)}</strong><span class="cell-sub">${esc(d.donor_email||d.donor_phone)}</span></td><td>${d.amount?esc(money(d.amount,d.currency||'TZS')):'-'}</td><td>${esc(d.kind)}</td><td>${statusSel(d.id,d.status,['submitted','reviewed','verified','approved','rejected'],'/api/admin/donations/{id}/status',loadDonations)}</td><td>${esc(fmtDate(d.created_at))}</td><td><button class="btn-xs primary" data-view-don="${d.id}">View</button></td></tr>`).join('') || '<tr><td colspan="7">No donations yet.</td></tr>';
    bindStatusSelects(loadDonations);
    $$('[data-view-don]').forEach(b=>b.addEventListener('click',()=>{ const d=items.find(x=>x.id==b.dataset.viewDon); alert(d?`Ref: ${d.reference}\nName: ${d.donor_name}\nEmail: ${d.donor_email}\nPhone: ${d.donor_phone}\nAmount: ${d.amount||'-'} ${d.currency}\nMethod: ${d.method}\nKind: ${d.kind}\nStatus: ${d.status}\nMessage: ${d.message}\nEvidence: ${d.evidence_note}`:''); }));
  }

  // VOLUNTEERS
  async function loadVolunteers(){ const r=await api('/api/admin/volunteers'); const items=r.data||[];
    $('#volunteersTable').innerHTML = items.map(v=>`<tr><td><strong>${esc(v.full_name)}</strong><span class="cell-sub">${esc(v.location)}</span></td><td>${esc(v.email||v.phone)}</td><td>${esc((v.interests||'').slice(0,60))}</td><td>${statusSel(v.id,v.status,['pending','reviewed','approved','declined'],'/api/admin/volunteers/{id}/status',loadVolunteers)}</td><td>${esc(fmtDate(v.created_at))}</td><td><button class="btn-xs primary" data-view-vol="${v.id}">View</button></td></tr>`).join('') || '<tr><td colspan="6">No volunteer applications.</td></tr>';
    bindStatusSelects(loadVolunteers);
    $$('[data-view-vol]').forEach(b=>b.addEventListener('click',()=>{ const v=items.find(x=>x.id==b.dataset.viewVol); alert(v?`Name: ${v.full_name}\nEmail: ${v.email}\nPhone: ${v.phone}\nLocation: ${v.location}\nInterests: ${v.interests}\nSkills: ${v.skills}\nAvailability: ${v.availability}\nMotivation: ${v.motivation}\nConsent: ${v.consent?'Yes':'No'}`:''); }));
  }

  // PARTNERSHIPS
  async function loadPartnerships(){ const r=await api('/api/admin/partnerships'); const items=r.data||[];
    $('#partnershipsTable').innerHTML = items.map(p=>`<tr><td><strong>${esc(p.organization_name)}</strong><span class="cell-sub">${esc(p.contact_person)}</span></td><td>${esc(p.email||p.phone)}</td><td>${esc(p.partnership_type)}</td><td>${statusSel(p.id,p.status,['pending','reviewed','approved','declined'],'/api/admin/partnerships/{id}/status',loadPartnerships)}</td><td>${esc(fmtDate(p.created_at))}</td><td><button class="btn-xs primary" data-view-par="${p.id}">View</button></td></tr>`).join('') || '<tr><td colspan="6">No partnership inquiries.</td></tr>';
    bindStatusSelects(loadPartnerships);
    $$('[data-view-par]').forEach(b=>b.addEventListener('click',()=>{ const p=items.find(x=>x.id==b.dataset.viewPar); alert(p?`Org: ${p.organization_name}\nContact: ${p.contact_person}\nEmail: ${p.email}\nPhone: ${p.phone}\nType: ${p.partnership_type}\nMessage: ${p.message}`:''); }));
  }

  // ORDERS
  async function loadOrders(){ const r=await api('/api/admin/orders'); const items=r.data||[];
    $('#ordersTable').innerHTML = items.map(o=>`<tr><td>${esc(o.reference)}</td><td><strong>${esc(o.customer_name)}</strong><span class="cell-sub">${esc(o.customer_phone||o.customer_email)}</span></td><td>${esc(money(o.total_amount,o.currency||'TZS'))}</td><td>${statusSel(o.id,o.status,['pending','confirmed','fulfilled','cancelled'],'/api/admin/orders/{id}/status',loadOrders)}</td><td>${esc(fmtDate(o.created_at))}</td><td><button class="btn-xs primary" data-view-ord="${o.id}">View</button></td></tr>`).join('') || '<tr><td colspan="6">No orders.</td></tr>';
    bindStatusSelects(loadOrders);
    $$('[data-view-ord]').forEach(b=>b.addEventListener('click',()=>{ const o=items.find(x=>x.id==b.dataset.viewOrd); if(!o) return; const itemsList=(o.items||[]).map(i=>`${i.product_name} x${i.quantity} = ${money(i.line_total)}`).join('\n'); alert(`Ref: ${o.reference}\nCustomer: ${o.customer_name}\nPhone: ${o.customer_phone}\nEmail: ${o.customer_email}\nLocation: ${o.customer_location}\nTotal: ${money(o.total_amount,o.currency)}\nStatus: ${o.status}\n\nItems:\n${itemsList}\n\nNote: ${o.note||''}`); }));
  }

  // CONTACTS
  async function loadContacts(){ const r=await api('/api/admin/contacts'); const items=r.data||[];
    $('#contactsTable').innerHTML = items.map(c=>`<tr><td>${esc(c.full_name)}</td><td>${esc(c.email||c.phone)}</td><td>${esc(c.subject)}</td><td>${statusSel(c.id,c.status,['new','read','replied','archived'],'/api/admin/contacts/{id}/status',loadContacts)}</td><td>${esc(fmtDate(c.created_at))}</td><td><button class="btn-xs primary" data-view-msg="${c.id}">View</button></td></tr>`).join('') || '<tr><td colspan="6">No messages.</td></tr>';
    bindStatusSelects(loadContacts);
    $$('[data-view-msg]').forEach(b=>b.addEventListener('click',()=>{ const c=items.find(x=>x.id==b.dataset.viewMsg); alert(c?`From: ${c.full_name}\nEmail: ${c.email}\nPhone: ${c.phone}\nSubject: ${c.subject}\n\n${c.message}`:''); }));
  }

  // NEWSLETTER
  async function loadNewsletter(){ const r=await api('/api/admin/newsletter'); const items=r.data||[];
    $('#newsletterTable').innerHTML = items.map(n=>`<tr><td>${esc(n.email)}</td><td>${esc(n.name)}</td><td><span class="status status-${esc(n.status)}">${esc(n.status)}</span></td><td>${esc(fmtDate(n.created_at))}</td></tr>`).join('') || '<tr><td colspan="4">No subscribers.</td></tr>';
  }

  // IMPACT
  const impactFields = [
    {name:'label_en',label:'Label (EN)'},{name:'label_sw',label:'Label (SW)'},
    {name:'value',label:'Value',type:'number',step:'0.01'},{name:'suffix',label:'Suffix (e.g. +, %)'},
    {name:'period',label:'Period (e.g. 2025-2026)'},{name:'source',label:'Source'},
    {name:'verification_status',label:'Verification',type:'select',options:['pending','verified','approved'].map(v=>({value:v,label:v}))},
    {name:'public_visible',label:'Public visible (1/0)',type:'number'},{name:'sort_order',label:'Sort order',type:'number'}
  ];
  async function loadImpact(){ const r=await api('/api/admin/impact'); const items=r.data||[];
    $('#impactTable').innerHTML = items.map(i=>`<tr><td>${esc(i.label_en)}</td><td>${esc(i.value)}${esc(i.suffix||'')}</td><td>${esc(i.period)}</td><td><span class="status status-${esc(i.verification_status)}">${esc(i.verification_status)}</span></td><td>${i.public_visible?'Yes':'No'}</td><td>${actionsHtml(i.id,null,'/api/admin/impact/{id}',loadImpact)}</td></tr>`).join('') || '<tr><td colspan="6">No impact stats.</td></tr>';
    bindActions(loadImpact,(id)=>openImpactForm(items.find(x=>x.id===id)));
  }
  function openImpactForm(item){ $('#impactFormWrap').innerHTML=formHtml('impactForm',impactFields,item||{public_visible:0,verification_status:'pending'},item?'Update Stat':'Create Stat'); bindForm('impactForm', async (obj)=>{ if(item) await api('/api/admin/impact/'+item.id,{method:'PUT',body:JSON.stringify(obj)}); else await api('/api/admin/impact',{method:'POST',body:JSON.stringify(obj)}); $('#impactFormWrap').innerHTML=''; loadImpact(); }); }
  $('#newImpactBtn').addEventListener('click', ()=>openImpactForm(null));

  // LEADERSHIP
  const leaderFields = [
    {name:'full_name',label:'Full name'},{name:'position_en',label:'Position (EN)'},{name:'position_sw',label:'Position (SW)'},
    {name:'image_url',label:'Photo URL',full:true},{name:'sort_order',label:'Sort order',type:'number'},{name:'public_visible',label:'Public visible (1/0)',type:'number'},
    {name:'bio_en',label:'Bio (EN)',type:'textarea',full:true},{name:'bio_sw',label:'Bio (SW)',type:'textarea',full:true},
    {name:'responsibilities_en',label:'Responsibilities (EN)',type:'textarea'},{name:'responsibilities_sw',label:'Responsibilities (SW)',type:'textarea'}
  ];
  async function loadLeadership(){ const r=await api('/api/admin/leadership'); const items=r.data||[];
    $('#leadershipTable').innerHTML = items.map(l=>`<tr><td>${esc(l.full_name)}</td><td>${esc(l.position_en)}</td><td>${l.public_visible?'Yes':'No'}</td><td>${actionsHtml(l.id,null,'/api/admin/leadership/{id}',loadLeadership)}</td></tr>`).join('') || '<tr><td colspan="4">No leadership profiles.</td></tr>';
    bindActions(loadLeadership,(id)=>openLeaderForm(items.find(x=>x.id===id)));
  }
  function openLeaderForm(item){ $('#leaderFormWrap').innerHTML=formHtml('leaderForm',leaderFields,item||{public_visible:1},item?'Update Leader':'Add Leader'); bindForm('leaderForm', async (obj)=>{ if(item) await api('/api/admin/leadership/'+item.id,{method:'PUT',body:JSON.stringify(obj)}); else await api('/api/admin/leadership',{method:'POST',body:JSON.stringify(obj)}); $('#leaderFormWrap').innerHTML=''; loadLeadership(); }); }
  $('#newLeaderBtn').addEventListener('click', ()=>openLeaderForm(null));

  // REPORTS
  const reportFields = [
    {name:'title_en',label:'Title (EN)'},{name:'title_sw',label:'Title (SW)'},
    {name:'category',label:'Category',type:'select',options:['general','financial','activity','annual','impact'].map(v=>({value:v,label:v}))},
    {name:'period',label:'Period'},{name:'file_url',label:'File URL',full:true},
    {name:'summary_en',label:'Summary (EN)',type:'textarea'},{name:'summary_sw',label:'Summary (SW)',type:'textarea'},
    {name:'public_visible',label:'Public visible (1/0)',type:'number'},{name:'published_at',label:'Published date (YYYY-MM-DD)'}
  ];
  async function loadReports(){ const r=await api('/api/admin/reports'); const items=r.data||[];
    $('#reportsTable').innerHTML = items.map(x=>`<tr><td>${esc(x.title_en)}</td><td>${esc(x.category)}</td><td>${esc(x.period)}</td><td>${x.public_visible?'Yes':'No'}</td><td>${actionsHtml(x.id,null,'/api/admin/reports/{id}',loadReports)}</td></tr>`).join('') || '<tr><td colspan="5">No reports.</td></tr>';
    bindActions(loadReports,(id)=>openReportForm(items.find(x=>x.id===id)));
  }
  function openReportForm(item){ $('#reportFormWrap').innerHTML=formHtml('reportForm',reportFields,item||{public_visible:0},item?'Update Report':'Create Report'); bindForm('reportForm', async (obj)=>{ if(item) await api('/api/admin/reports/'+item.id,{method:'PUT',body:JSON.stringify(obj)}); else await api('/api/admin/reports',{method:'POST',body:JSON.stringify(obj)}); $('#reportFormWrap').innerHTML=''; loadReports(); }); }
  $('#newReportBtn').addEventListener('click', ()=>openReportForm(null));

  // MEDIA
  const mediaFields = [
    {name:'title_en',label:'Title (EN)'},{name:'title_sw',label:'Title (SW)'},
    {name:'kind',label:'Kind',type:'select',options:['photo','video','document'].map(v=>({value:v,label:v}))},
    {name:'category',label:'Category'},{name:'url',label:'Media URL',full:true},{name:'thumbnail_url',label:'Thumbnail URL',full:true},
    {name:'caption_en',label:'Caption (EN)',type:'textarea'},{name:'caption_sw',label:'Caption (SW)',type:'textarea'},
    {name:'consent_confirmed',label:'Consent confirmed (1/0)',type:'number'},{name:'public_visible',label:'Public visible (1/0)',type:'number'}
  ];
  async function loadMedia(){ const r=await api('/api/admin/media'); const items=r.data||[];
    $('#mediaTable').innerHTML = items.map(m=>`<tr><td>${esc(m.title_en)}</td><td>${esc(m.kind)}</td><td>${esc(m.category)}</td><td>${m.public_visible?'Yes':'No'}</td><td>${actionsHtml(m.id,null,'/api/admin/media/{id}',loadMedia)}</td></tr>`).join('') || '<tr><td colspan="5">No media.</td></tr>';
    bindActions(loadMedia,(id)=>openMediaForm(items.find(x=>x.id===id)));
  }
  function openMediaForm(item){ $('#mediaFormWrap').innerHTML=formHtml('mediaForm',mediaFields,item||{public_visible:1,consent_confirmed:0},item?'Update Media':'Save Media'); bindForm('mediaForm', async (obj)=>{ if(item) await api('/api/admin/media/'+item.id,{method:'PUT',body:JSON.stringify(obj)}); else await api('/api/admin/media',{method:'POST',body:JSON.stringify(obj)}); $('#mediaFormWrap').innerHTML=''; loadMedia(); }); }
  $('#newMediaBtn').addEventListener('click', ()=>openMediaForm(null));

  // STORIES
  const storyFields = [
    {name:'title_en',label:'Title (EN)'},{name:'title_sw',label:'Title (SW)'},
    {name:'image_url',label:'Image URL',full:true},
    {name:'status',label:'Status',type:'select',options:['draft','published','archived'].map(v=>({value:v,label:v}))},
    {name:'consent_confirmed',label:'Consent confirmed (1/0)',type:'number'},{name:'safeguarding_reviewed',label:'Safeguarding reviewed (1/0)',type:'number'},
    {name:'published_at',label:'Published date (YYYY-MM-DD)'},
    {name:'body_en',label:'Body (EN)',type:'textarea',full:true},{name:'body_sw',label:'Body (SW)',type:'textarea',full:true}
  ];
  async function loadStories(){ const r=await api('/api/admin/stories'); const items=r.data||[];
    $('#storiesTable').innerHTML = items.map(s=>`<tr><td>${esc(s.title_en)}</td><td>${s.consent_confirmed?'Yes':'No'}</td><td>${s.safeguarding_reviewed?'Yes':'No'}</td><td><span class="status status-${esc(s.status)}">${esc(s.status)}</span></td><td>${actionsHtml(s.id,null,'/api/admin/stories/{id}',loadStories)}</td></tr>`).join('') || '<tr><td colspan="5">No stories.</td></tr>';
    bindActions(loadStories,(id)=>openStoryForm(items.find(x=>x.id===id)));
  }
  function openStoryForm(item){ $('#storyFormWrap').innerHTML=formHtml('storyForm',storyFields,item||{status:'draft',consent_confirmed:0,safeguarding_reviewed:0},item?'Update Story':'Create Story'); bindForm('storyForm', async (obj)=>{ if(item) await api('/api/admin/stories/'+item.id,{method:'PUT',body:JSON.stringify(obj)}); else await api('/api/admin/stories',{method:'POST',body:JSON.stringify(obj)}); $('#storyFormWrap').innerHTML=''; loadStories(); }); }
  $('#newStoryBtn').addEventListener('click', ()=>openStoryForm(null));

  // SETTINGS
  async function loadSettings(){ const r=await api('/api/admin/settings'); const map={}; (r.data||[]).forEach(s=>map[s.key]=s.value);
    const form = $('#settingsForm'); form.querySelectorAll('[name]').forEach(inp=>{ if(map[inp.name] !== undefined) inp.value = map[inp.name]; });
  }
  $('#settingsForm').addEventListener('submit', async (e)=>{ e.preventDefault(); const fd=new FormData(e.target); const obj={}; fd.forEach((v,k)=>obj[k]=v);
    try{ await api('/api/admin/settings',{method:'POST',body:JSON.stringify(obj)}); showNote($('#settingsMsg'), 'Saved.', true); }
    catch(err){ showNote($('#settingsMsg'), err.message, false); }
  });

  // USERS
  async function loadUsers(){ const r=await api('/api/admin/users'); const items=r.data||[];
    $('#usersTable').innerHTML = items.map(u=>`<tr><td>${esc(u.name)}</td><td>${esc(u.email)}</td><td>${esc(u.role)}</td><td>${u.is_active?'Yes':'No'}</td><td>${state.user.role==='founder' && u.id!==state.user.id ? `<button class="btn-xs" data-toggle-user="${u.id}">${u.is_active?'Disable':'Enable'}</button>` : '-'}</td></tr>`).join('') || '<tr><td colspan="5">No users.</td></tr>';
    $$('[data-toggle-user]').forEach(b=>b.addEventListener('click', async ()=>{ try{ await api('/api/admin/users/'+b.dataset.toggleUser+'/toggle',{method:'POST',body:'{}'}); loadUsers(); }catch(e){ toast(e.message); } }));
  }
  $('#userForm').addEventListener('submit', async (e)=>{ e.preventDefault(); const fd=new FormData(e.target); const obj={}; fd.forEach((v,k)=>obj[k]=v);
    try{ await api('/api/admin/users',{method:'POST',body:JSON.stringify(obj)}); showNote($('#userMsg'), 'User created.', true); e.target.reset(); loadUsers(); }
    catch(err){ showNote($('#userMsg'), err.message, false); }
  });

  // AUDIT
  async function loadAudit(){ const r=await api('/api/admin/audit'); const items=r.data||[];
    $('#auditTable').innerHTML = items.map(a=>`<tr><td>${esc(fmtDate(a.created_at))}</td><td>${esc(a.user_name||'System')}</td><td>${esc(a.action)}</td><td>${esc(a.entity_type)} ${esc(a.entity_id)}</td><td>${esc(a.details)}</td></tr>`).join('') || '<tr><td colspan="5">No audit logs.</td></tr>';
  }

  // start
  checkAuth();
})();

