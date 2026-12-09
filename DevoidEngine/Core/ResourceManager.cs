using DevoidEngine.Logging;
using DevoidEngine.Util;

namespace DevoidEngine.Core
{
    public class ResourceManager
    {
        private readonly RIDOwner<Resource> _resources;

        public ResourceManager()
        {
            DevoidLog.Log(LogLevel.Info, LogCategory.Core, "Resource manager initialized.");
            _resources = new RIDOwner<Resource>();
        }




    }
}
