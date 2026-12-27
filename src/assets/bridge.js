(function(){
var B=window.HF_BASE,N=window.HF_NAME,acts={},over=false;
function post(k,body){return fetch(B+k+'/'+N,{method:'POST',body:body==null?'':body}).then(function(r){return r.text().then(function(t){if(!r.ok)throw new Error(t);return t})})}
function err(m){post('error',String(m)).catch(function(){})}
addEventListener('error',function(e){err((e.message||e)+' line '+(e.lineno||'?'))});
addEventListener('unhandledrejection',function(e){err(e.reason&&e.reason.message||e.reason)});
function names(){return Object.keys(acts).map(function(k){return k+(acts[k].help?' ('+acts[k].help+')':'')}).join(', ')}
var hello=false;function greet(){if(hello)post('hello',names()).catch(function(){})}
window.hf={
 action:function(name,help,fn){acts[name]={help:help,fn:fn};greet()},
 state:function(o){post('state',JSON.stringify(o)).catch(function(){})},
 say:function(t){post('say',String(t)).catch(function(){})},
 task:function(t){if(navigator.userActivation&&!navigator.userActivation.isActive){err('hf.task only works from a click');return}post('task',String(t)).catch(function(){})},
 ask:function(p,image){return post('ask',JSON.stringify({prompt:p,image:image||null}))},
 save:function(o){return post('save',JSON.stringify(o))},
 load:function(){return post('load').then(JSON.parse)}
};
async function handle(m){
 if(m.kind=='reload'){over=true;location.reload();return}
 if(m.kind=='close'){window.close();return}
 var r;try{
  if(m.kind=='run')r=await (0,eval)(m.js);
  else{var a=acts[m.name];r=a?await a.fn(m.value):'Unknown action. Available: '+names()}
 }catch(e){r='Error: '+e.message}
 post('reply',JSON.stringify({cid:m.cid,result:r===undefined?'done':typeof r=='string'?r:JSON.stringify(r)})).catch(function(){})
}
async function poll(){var miss=0;while(!over){try{var t=await post('poll');miss=0;if(t)handle(JSON.parse(t))}catch(e){if(++miss>20)return;await new Promise(function(r){setTimeout(r,1000)})}}}
addEventListener('pagehide',function(){if(!over)navigator.sendBeacon(B+'bye/'+N,'')});
addEventListener('DOMContentLoaded',function(){setTimeout(function(){hello=true;greet();poll()},0)});
})();
