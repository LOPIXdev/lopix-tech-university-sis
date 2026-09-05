using System;
using System.Configuration;
using System.Diagnostics;
using Microsoft.Owin;
using Owin;

[assembly: OwinStartup(typeof(OBSbbs.Startup))]

namespace OBSbbs
{
    // YORA icin OWIN giris noktasi. Yora.Enabled false ise hicbir hub map edilmez.
    public class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            try
            {
                bool enabled = false;
                bool.TryParse(ConfigurationManager.AppSettings["Yora.Enabled"], out enabled);

                if (!enabled)
                {
                    return;
                }

                app.MapSignalR();
            }
            catch (Exception ex)
            {
                Trace.TraceError("[YORA][OWIN] Baslatma hatasi: " + ex.Message);
            }
        }
    }
}
