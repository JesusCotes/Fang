const icons = {
  potion: '<path fill="#bda16a" d="M9 2h6v3H9z"/><path fill="#83b9c3" d="M9 5h6v4l4 4v7H5v-7l4-4z"/><path fill="#bc6474" d="M7 13h10v6H7z"/><path fill="#f7d1bc" d="M8 12h2v4H8z"/>',
  key: '<path fill="#d9b878" d="M4 4h7v2h2v5l-2 2H8l-5 7H1v-3l5-6H4L2 9V6h2z"/><path fill="#263744" d="M5 7h5v3H5z"/><path fill="#d9b878" d="M3 15h4v3H3z"/>',
  herb: '<path fill="#59947a" d="M11 21V10L4 6v7l7 3 2-6 7-6v7l-7 5v5z"/><path fill="#a6c995" d="M5 7l6 5-6-2zm14-2-6 7 6-4z"/>',
  sword: '<path fill="#a9c5ce" d="M18 2h4v4L10 18l-4-4z"/><path fill="#e0e3d0" d="M19 3h2L8 16l-1-1z"/><path fill="#d9b878" d="M3 12l9 9-2 2-9-9z"/><path fill="#92684b" d="M5 17l3 3-4 4H1v-3z"/>',
  seal: '<path fill="#d9b878" d="M8 2h8l5 6v8l-5 6H8l-5-6V8z"/><path fill="#477d88" d="M9 5h6l3 4v6l-4 4h-4l-4-4V9z"/><path fill="#9cdee2" d="M12 7l4 5-4 5-4-5z"/>',
  scroll: '<path fill="#d8bf87" d="M5 3h14v3l-2 2v10l-3 3H4v-4l2-2V7H3V5z"/><path fill="#927653" d="M8 8h8v1H8zm0 3h7v1H8zm0 3h5v1H8z"/>'
};
const icon = name => '<svg class="item-icon" viewBox="0 0 24 24" shape-rendering="crispEdges" aria-hidden="true">'+icons[name]+'</svg>';
const portrait = '<svg viewBox="0 0 48 48" shape-rendering="crispEdges" aria-label="Retrato ilustrativo del guardia" role="img">'+
  '<path fill="#101c27" d="M5 48v-8h4v-6h6v-4h18v4h6v6h4v8z"/>'+
  '<path fill="#47636d" d="M7 48v-8h5v-5h8v-4h9v4h8v5h5v8z"/>'+
  '<path fill="#b59b68" d="M10 40h6v8h-6zm23 0h6v8h-6zM15 34h4v3h-4zm16 0h4v3h-4z"/>'+
  '<path fill="#263c4a" d="M13 11h4V6h15v3h4v6h2v12h-5v6H15v-5h-4V15h2z"/>'+
  '<path fill="#718992" d="M15 11h3V7h13v3h4v6H14v-3h1z"/>'+
  '<path fill="#a6afb0" d="M18 8h11v2H18zm-3 5h18v2H15z"/>'+
  '<path fill="#b98260" d="M16 17h16v10h-3v4H19v-3h-3z"/>'+
  '<path fill="#e0ad7b" d="M18 18h11v8h-3v3h-6v-3h-2z"/>'+
  '<path fill="#26303a" d="M17 19h5v2h-5zm9 0h5v2h-5zm-6 8h8v2h-8z"/>'+
  '<path fill="#536b75" d="M12 16h4v11h-3zm20 0h4v11h-4z"/>'+
  '<path fill="#d9b878" d="M22 35h5v5h-5z"/><path fill="#29414e" d="M19 39h11v9H19z"/></svg>';
const items = [
  {name:'Poción de vida',type:'Consumibles',icon:'potion',count:3,desc:'Restaura 30 puntos de vida a un aliado.',use:true},
  {name:'Hierba curativa',type:'Consumibles',icon:'herb',count:5,desc:'Una hierba que ayuda a recuperar la salud.',use:true},
  {name:'Llave de bronce',type:'Objetos clave',icon:'key',count:1,desc:'Abre una antigua cerradura del corredor.'},
  {name:'Espada antigua',type:'Equipo',icon:'sword',count:1,desc:'Una hoja de buen equilibrio. Equipo de ejemplo.'},
  {name:'Sello del corredor',type:'Objetos clave',icon:'seal',count:1,desc:'Un sello que reconoce la guardia del castillo.'}
];
const quests = [
  {name:'El corredor cerrado',state:'En curso',desc:'La guardia ha cerrado el paso. Investiga cómo abrir la puerta del corredor.',goals:[['Hablar con el guardia',true],['Encontrar la llave de bronce',false],['Abrir la puerta',false]]},
  {name:'Una señal en la entrada',state:'En curso',desc:'La exploradora busca una señal que confirme que el camino es seguro.',goals:[['Hablar con la exploradora',true],['Examinar la placa',false]]},
  {name:'El primer paso',state:'Completada',desc:'Exploraste la entrada y encontraste al guardia.',goals:[['Llegar a la entrada',true],['Hablar con el guardia',true]]}
];
const lines = [
  'El corredor permanece cerrado. La llave de bronce desapareció hace poco.',
  'Si encuentras la llave, podrás continuar hacia el salón del trono.',
  'Ten cuidado. Algunos guardianes siguen patrullando el camino.'
];
const choices = ['¿Dónde viste la llave por última vez?','Revisaré el corredor.','Por ahora, me marcho.'];
const responses = ['La vi cerca de las cajas, junto a la entrada.','Gracias. Te esperaré aquí.','Que tengas buen viaje.'];
const views = {
  dialogue:['Diálogo contextual','Retrato pequeño, nombre y texto en la parte inferior. El escenario permanece visible.','Pulsa Continuar, Espacio o E para avanzar.'],
  choice:['Decisiones en diálogo','Las respuestas aparecen bajo la frase. El foco dorado identifica una sola opción.','Pulsa una respuesta o usa las flechas y Espacio.'],
  inventory:['Inventario','Categorías, cuadrícula de objetos y detalle lateral. El contenido se filtra sin salir de la ventana.','Selecciona una categoría y un objeto. Usar simula consumir una unidad.'],
  quests:['Libro de misiones','Lista de misiones a la izquierda y objetivos de la misión elegida a la derecha.','Selecciona una misión y pulsa Seguir misión para marcarla.']
};
let view='dialogue', line=0, choice=0, response=null, category='Todos', item=0, quest=0, tracked=0, message='', closed=false;
const screen=document.getElementById('screen');
function setStyle(style){
  document.body.classList.toggle('translucent',style==='translucent');
  document.querySelectorAll('[data-style]').forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.style===style)));
}
const opacity=document.getElementById('opacity');
function setOpacity(){
  document.documentElement.style.setProperty('--shade-alpha',String(Number(opacity.value)/100));
  document.getElementById('opacityValue').textContent=opacity.value+'%';
}
opacity.addEventListener('input',setOpacity);
setOpacity();
const blur=document.getElementById('blur');
const blurParam=new URLSearchParams(location.search).get('blur');
if(blurParam!==null&&Number.isFinite(Number(blurParam)))blur.value=String(Math.max(0,Math.min(20,Number(blurParam))));
function setBlur(){
  document.documentElement.style.setProperty('--backdrop-blur',blur.value+'px');
  document.getElementById('blurValue').textContent=blur.value+' px';
}
blur.addEventListener('input',setBlur);
setBlur();
const esc = '<button class="close" data-close="1">Esc · Cerrar</button>';
function render(){
  document.querySelectorAll('[data-view]').forEach(b=>b.setAttribute('aria-pressed',String(b.dataset.view===view&&!closed)));
  const info=views[view];
  document.getElementById('caption').textContent=info[0];
  document.getElementById('description').textContent=info[1];
  document.getElementById('controls').textContent=info[2];
  if(closed){screen.innerHTML='<div class="dialogue" style="grid-template-columns:1fr"><button class="ui-button" data-reopen="1">Abrir vista previa</button></div>';return;}
  if(view==='dialogue'||view==='choice'){
    const choosing=view==='choice'&&response===null;
    const text=view==='choice'?(response===null?'¿Necesitas saber algo más sobre el corredor?':responses[response]):lines[line];
    screen.innerHTML='<section class="dialogue"><div class="portrait">'+portrait+'</div><div>'+
      '<div class="kicker">Conversación</div><h2 class="speaker display">Guardia de entrada</h2><div class="rule"></div>'+
      '<p class="line-text">'+text+'</p>'+
      (choosing?'<div class="choices">'+choices.map((c,i)=>'<button class="ui-button '+(choice===i?'selected':'')+'" data-choice="'+i+'">'+c+'</button>').join('')+'</div>':
      '<div class="dialogue-footer"><span>Espacio · Continuar</span><button class="ui-button selected" data-next="1">Continuar ▸</button></div>')+'</div></section>';
  }else if(view==='inventory'){
    const filtered=items.map((v,i)=>i).filter(i=>category==='Todos'||items[i].type===category);
    const selected=items[item];
    screen.innerHTML='<div class="veil"></div><section class="window"><div class="window-header"><div><div class="kicker">Menú de exploración</div><h2 class="window-title display">Inventario</h2></div>'+esc+'</div><div class="rule"></div>'+
      '<div class="window-body"><div><div class="category">'+['Todos','Consumibles','Objetos clave','Equipo'].map(c=>'<button class="'+(category===c?'active':'')+'" data-category="'+c+'">'+c+'</button>').join('')+'</div>'+
      '<div class="item-grid">'+filtered.map(i=>'<button class="slot '+(item===i?'active':'')+'" data-item="'+i+'"><span class="count">×'+items[i].count+'</span>'+icon(items[i].icon)+'<span>'+items[i].name+'</span></button>').join('')+'</div></div>'+
      '<aside class="detail"><div class="detail-art">'+icon(selected.icon)+'</div><div class="kicker">'+selected.type+'</div><h3>'+selected.name+'</h3><p>'+selected.desc+'</p>'+
      (selected.use?'<button class="ui-button selected" data-use="1" '+(selected.count<1?'disabled':'')+'>Usar objeto</button>':'')+'</aside></div>'+
      '<div class="window-footer"><span>'+ (message||'Selecciona un objeto para ver sus detalles')+'</span><span>Inventario de grupo</span></div></section>';
  }else{
    const q=quests[quest];
    screen.innerHTML='<div class="veil"></div><section class="window"><div class="window-header"><div><div class="kicker">Registro de exploración</div><h2 class="window-title display">Libro de misiones</h2></div>'+esc+'</div><div class="rule"></div>'+
      '<div class="window-body quest-body"><div class="quest-list">'+quests.map((v,i)=>'<button class="'+(quest===i?'active':'')+'" data-quest="'+i+'">'+v.name+'<small>'+v.state+(tracked===i?' · Seguida':'')+'</small></button>').join('')+'</div>'+
      '<article class="detail quest-detail"><div class="badge">'+q.state+'</div><h3>'+q.name+'</h3><div class="rule"></div><p>'+q.desc+'</p><div class="kicker" style="margin-top:.8cqw">Objetivos</div>'+
      '<ul class="objectives">'+q.goals.map(g=>'<li class="'+(g[1]?'done':'')+'">'+(g[1]?'✓':'◇')+' '+g[0]+'</li>').join('')+'</ul>'+
      (q.state!=='Completada'?'<button class="ui-button selected" data-track="1">'+(tracked===quest?'Dejar de seguir':'Seguir misión')+'</button>':'')+'</article></div>'+
      '<div class="window-footer"><span>Misiones · '+quests.length+'</span><span>Registro del grupo</span></div></section>';
  }
}
function setView(v){view=v;closed=false;message='';if(v==='dialogue')line=0;if(v==='choice'){choice=0;response=null;}render();}
function next(){
  if(view==='dialogue'){if(line<lines.length-1)line++;else{setView('choice');return;}}
  else if(view==='choice'){if(response!==null){setView('dialogue');return;}response=choice;}
  render();
}
document.addEventListener('click',e=>{
  const b=e.target.closest('button');if(!b)return;
  const d=b.dataset;
  if(d.style){setStyle(d.style);return;}
  if(d.view){setView(d.view);screen.focus({preventScroll:true});return;}
  if(d.close){closed=true;render();return;}
  if(d.reopen){closed=false;render();return;}
  if(d.next){next();return;}
  if(d.choice!==undefined){choice=Number(d.choice);response=choice;}
  if(d.category){category=d.category;item=Math.max(0,items.findIndex(i=>category==='Todos'||i.type===category));message='';}
  if(d.item!==undefined){item=Number(d.item);message='';}
  if(d.use&&items[item].count>0){items[item].count--;message=items[item].name+' · Objeto utilizado';}
  if(d.quest!==undefined)quest=Number(d.quest);
  if(d.track)tracked=tracked===quest?-1:quest;
  render();
});
document.addEventListener('keydown',e=>{
  if(e.target.closest('nav, .below, .appearance'))return;
  if(e.key==='Escape'){closed=!closed;render();return;}
  if(closed)return;
  if(view==='choice'&&response===null&&['ArrowUp','ArrowDown'].includes(e.key)){
    e.preventDefault();choice=(choice+(e.key==='ArrowDown'?1:-1)+choices.length)%choices.length;render();return;
  }
  if((e.code==='Space'||e.key==='Enter'||(view==='dialogue'&&e.key.toLowerCase()==='e'))&&(view==='dialogue'||view==='choice')){
    e.preventDefault();if(e.target.dataset?.choice!==undefined&&response===null)choice=Number(e.target.dataset.choice);
    if(!e.repeat)next();
  }
});
document.getElementById('restart').onclick=()=>setView(view);
const initialView=new URLSearchParams(location.search).get('vista');
const viewNames={dialogos:'dialogue',decisiones:'choice',inventario:'inventory',misiones:'quests'};
if(initialView&&Object.hasOwn(viewNames,initialView))setView(viewNames[initialView]);
render();
