using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FlexiBarStub4.DataOperations
{
    public class BarPhyPluginDoorComponent
    {
        private string[] intendedLockState;  // an array of strings reflecting the intended lock state. 
        private BarPhyPluginDoor parentPlugin;  // the door plugin to which this component belongs

        public BarPhyPluginDoorComponent()
        {

        }

        public BarPhyPluginDoorComponent(BarPhyPluginDoor pPlugin, string[] pIntendedLockState)
        {
            parentPlugin = pPlugin;
            intendedLockState = pIntendedLockState;
        }
        public BarPhyPluginDoor getParentPlugin()
        {
            return parentPlugin;
        }

        public void setParentPlugin(BarPhyPluginDoor pPlugin)
        {
            parentPlugin = pPlugin;
        }

        public string[] getIntendedLockState()
        {
            return intendedLockState;
        }

        public void setIntendedLockState(string[] pIntendedLockState)
        {
            intendedLockState = pIntendedLockState;
        }
    }
}
