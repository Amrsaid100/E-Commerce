import{J as p,N as l,R as s,_ as u,g as o,j as c,pc as h,qc as g,w as d}from"./chunk-IMWBZEU2.js";var f=class a{constructor(t,i){this.api=t;this.document=i}pixelsSubject=new o([]);pixels$=this.pixelsSubject.asObservable();initialized=!1;loadActivePixels(){return this.api.get(`${h.marketingPixelsEndpoint}/active`).pipe(p(t=>{this.pixelsSubject.next(t||[]),this.injectPixels(t||[]),this.initialized=!0}),d(t=>(console.error("Failed to load marketing pixels",t),this.initialized=!0,this.pixelsSubject.next([]),c([]))))}getActivePixelsSnapshot(){return this.pixelsSubject.value}trackPageView(){this.trackEvent("PageView")}trackViewContent(t){this.trackEvent("ViewContent",t)}trackAddToCart(t){this.trackEvent("AddToCart",t)}trackInitiateCheckout(t){this.trackEvent("InitiateCheckout",t)}trackPurchase(t){this.trackEvent("Purchase",t)}trackLead(t){this.trackEvent("Lead",t)}trackEvent(t,i){let e=this.pixelsSubject.value.filter(n=>n.isActive);if(e.length)for(let n of e)this.dispatchEvent(n,t,i)}injectPixels(t){if(this.document?.head)for(let i of t.filter(e=>e.isActive))this.injectPlatformBootstrap(i),this.injectCustomScript(i)}injectPlatformBootstrap(t){switch(t.platform){case"Meta":this.ensureScript("meta-pixel-lib","https://connect.facebook.net/en_US/fbevents.js"),this.runInline(`
          if (!window.fbq) {
            !function(f,b,e,v,n,t,s){if(f.fbq)return;n=f.fbq=function(){n.callMethod?
            n.callMethod.apply(n,arguments):n.queue.push(arguments)};if(!f._fbq)f._fbq=n;
            n.push=n;n.loaded=!0;n.version='2.0';n.queue=[];t=b.createElement(e);t.async=!0;
            t.src=v;s=b.getElementsByTagName(e)[0];s.parentNode.insertBefore(t,s)}(window, document,'script',
            'https://connect.facebook.net/en_US/fbevents.js');
          }
          fbq('init', '${this.escapeJs(t.pixelId)}');
        `,`meta-init-${t.id}`);break;case"TikTok":this.runInline(`
          (function (w, d, t) {
            w.TiktokAnalyticsObject = t;
            var ttq = w[t] = w[t] || [];
            ttq.methods = ['page', 'track', 'identify', 'instances', 'debug', 'on', 'off', 'once', 'ready', 'alias', 'group', 'enableCookie', 'disableCookie'];
            ttq.setAndDefer = function (t, e) {
              t[e] = function () {
                t.push([e].concat(Array.prototype.slice.call(arguments, 0)));
              };
            };
            for (var i = 0; i < ttq.methods.length; i++) ttq.setAndDefer(ttq, ttq.methods[i]);
            ttq.load = function (e, n) {
              var i = 'https://analytics.tiktok.com/i18n/pixel/events.js';
              ttq._i = ttq._i || [];
              ttq._i.push([e, n]);
              var s = d.createElement('script');
              s.type = 'text/javascript';
              s.async = true;
              s.src = i + '?sdkid=' + e + '&lib=' + t;
              var f = d.getElementsByTagName('script')[0];
              f.parentNode.insertBefore(s, f);
            };
            ttq.load('${this.escapeJs(t.pixelId)}');
            ttq.page();
          })(window, document, 'ttq');
        `,`tiktok-init-${t.id}`);break;case"Google":this.ensureScript(`google-gtag-lib-${t.pixelId}`,`https://www.googletagmanager.com/gtag/js?id=${encodeURIComponent(t.pixelId)}`),this.runInline(`
          window.dataLayer = window.dataLayer || [];
          function gtag(){dataLayer.push(arguments);} 
          window.gtag = window.gtag || gtag;
          gtag('js', new Date());
          gtag('config', '${this.escapeJs(t.pixelId)}');
        `,`google-init-${t.id}`);break;case"Snapchat":this.ensureScript("snapchat-pixel-lib","https://sc-static.net/scevent.min.js"),this.runInline(`
          window.snaptr = window.snaptr || function(){(window.snaptr.q = window.snaptr.q || []).push(arguments);};
          snaptr('init', '${this.escapeJs(t.pixelId)}');
        `,`snapchat-init-${t.id}`);break;case"LinkedIn":this.ensureScript("linkedin-pixel-lib","https://snap.licdn.com/li.lms-analytics/insight.min.js"),this.runInline(`
          window._linkedin_partner_id = '${this.escapeJs(t.pixelId)}';
          window.lintrk = window.lintrk || function(){window.lintrk.q = window.lintrk.q || []; window.lintrk.q.push(arguments);};
        `,`linkedin-init-${t.id}`);break}}injectCustomScript(t){if(!t.customScript||!this.document?.head)return;let i=`marketing-pixel-custom-${t.id}`;if(this.document.getElementById(i))return;let e=this.document.createElement("script");e.id=i,e.type="text/javascript",e.text=t.customScript,this.document.head.appendChild(e)}dispatchEvent(t,i,e){let n=this.normalizeEvent(i),r=globalThis;switch(t.platform){case"Meta":typeof r.fbq=="function"&&r.fbq("track",n,e||{});break;case"TikTok":r.ttq?.track&&r.ttq.track(n,e||{});break;case"Google":typeof r.gtag=="function"&&r.gtag("event",this.toGoogleEvent(n),e||{});break;case"Snapchat":typeof r.snaptr=="function"&&r.snaptr("track",this.toSnapEvent(n),e||{});break;case"LinkedIn":(n==="Purchase"||n==="Lead")&&typeof r.lintrk=="function"&&r.lintrk("track",{conversion_id:t.pixelId,conversion_value:e?.value??0});break}}normalizeEvent(t){switch(t.toLowerCase()){case"pageview":return"PageView";case"viewcontent":return"ViewContent";case"addtocart":return"AddToCart";case"initiatecheckout":return"InitiateCheckout";case"purchase":return"Purchase";case"lead":return"Lead";default:return"PageView"}}toGoogleEvent(t){switch(t){case"PageView":return"page_view";case"ViewContent":return"view_item";case"AddToCart":return"add_to_cart";case"InitiateCheckout":return"begin_checkout";case"Purchase":return"purchase";case"Lead":return"generate_lead";default:return t.toLowerCase()}}toSnapEvent(t){return t.toUpperCase()}ensureScript(t,i){if(!this.document?.head||this.document.getElementById(t))return;let e=this.document.createElement("script");e.id=t,e.async=!0,e.src=i,this.document.head.appendChild(e)}runInline(t,i){if(!this.document?.head||this.document.getElementById(i))return;let e=this.document.createElement("script");e.id=i,e.type="text/javascript",e.text=t,this.document.head.appendChild(e)}escapeJs(t){return t.replace(/\\/g,"\\\\").replace(/'/g,"\\'").replace(/\n/g,"")}static \u0275fac=function(i){return new(i||a)(s(g),s(u,8))};static \u0275prov=l({token:a,factory:a.\u0275fac,providedIn:"root"})};export{f as a};
