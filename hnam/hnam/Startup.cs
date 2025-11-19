using Microsoft.Owin;
using Owin;

[assembly: OwinStartupAttribute(typeof(hnam.Startup))]
namespace hnam
{
    public partial class Startup
    {
        public void Configuration(IAppBuilder app)
        {
            ConfigureAuth(app);
        }
    }
}
