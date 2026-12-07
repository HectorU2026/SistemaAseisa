// Una única opción activa; se normalizan los alias Razor /Index y las anclas.
function seleccionarNavegacion(enlaces,ruta,hash,origen='https://aseisa.invalid'){
 const normalizar=p=>(p.toLowerCase().replace(/\/index$/,'').replace(/\/$/,'')||'/');
 const actual=normalizar(ruta),ancla=hash.toLowerCase();
 const urls=enlaces.map(e=>new URL(e,origen));
 let i=urls.findIndex(u=>u.origin===origen&&normalizar(u.pathname)===actual&&u.hash.toLowerCase()===ancla);if(i>=0)return i;
 if(actual==='/')return urls.findIndex(u=>normalizar(u.pathname)==='/'&&!u.hash);
 let destino=/^\/(usuarios)(\/|$)/.test(actual)?'/usuarios':/^\/(configuracion|terminopago|metodopago)(\/|$)/.test(actual)?'/configuracion':actual.startsWith('/sistema/bitacora')?'/sistema/bitacora':null;
 if(destino)return urls.findIndex(u=>normalizar(u.pathname)===destino);
 const grupo=/^\/(ventas|facturacion|contacto)(\/|$)/.test(actual)?'#comercial':/^\/(inventario|compras|activosfijos)(\/|$)/.test(actual)?'#operaciones':/^\/(banco|cuentasporcobrar|cuentasporpagar|contabilidad|reportes)(\/|$)/.test(actual)?'#finanzas':null;
 return grupo?urls.findIndex(u=>normalizar(u.pathname)==='/'&&u.hash===grupo):-1;
}
if(typeof module==='object'&&module.exports)module.exports={seleccionarNavegacion};
if(typeof document!=='undefined')

document.addEventListener("DOMContentLoaded", () => {

    const toggle = document.getElementById("erpMenuToggle");
    const overlay = document.getElementById("erpSidebarOverlay");
    const sidebar = document.getElementById("erpSidebar");

    function closeMenu() {
        document.body.classList.remove("erp-menu-open");
        toggle?.setAttribute("aria-expanded", "false");
    }

    toggle?.addEventListener("click", () => {
        const isOpen =
            document.body.classList.toggle("erp-menu-open");

        toggle.setAttribute("aria-expanded", String(isOpen));
    });

    overlay?.addEventListener("click", closeMenu);

    document.addEventListener("keydown", event => {
        if (event.key === "Escape") closeMenu();
    });

    sidebar?.querySelectorAll(".erp-nav-link").forEach(link => {
        link.addEventListener("click", () => {
            if (window.innerWidth <= 991) closeMenu();
        });
    });

    const links = [...document.querySelectorAll('a.erp-nav-link[href]')];
    function actualizar(){
        const activo=seleccionarNavegacion(links.map(l=>l.href),window.location.pathname,window.location.hash,window.location.origin);
        links.forEach((link,i)=>{link.classList.toggle('active',i===activo);if(i===activo)link.setAttribute('aria-current',window.location.hash?'location':'page');else link.removeAttribute('aria-current');});
    }
    actualizar();window.addEventListener('hashchange',actualizar);
});
