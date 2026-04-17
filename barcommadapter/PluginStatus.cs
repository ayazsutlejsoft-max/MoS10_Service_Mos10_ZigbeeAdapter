using System;

namespace FlexiBarStub4.barcommadapter
{
    public class PluginStatus
    {
        public PluginStatus(int integer, bool b)
        {
            setInitialized(b);
            setPlugin(integer);
        }
        public bool isInitialized()
        {
            return initialized;
        }
        public void setInitialized(bool initialized)
        {
            this.initialized = initialized;
        }
        public int getPlugin()
        {
            return plugin;
        }
        public void setPlugin(int plugin)
        {
            this.plugin = plugin;
        }
        private bool initialized;
        private int plugin;
    }
}
