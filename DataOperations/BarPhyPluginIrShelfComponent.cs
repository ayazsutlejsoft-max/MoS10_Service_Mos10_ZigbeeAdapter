using FlexiBarStub4.barcommadapter.pluginstatus;
using NTPS5.BsnsOps.Model.Events;

namespace FlexiBarStub4.DataOperations
{
    /**
 * This object is used to track an array of sensor states and is a part of BarPhysicalPluginIrShelf.
 * Unfortunately, hibernate won't allow us to place an array as an attribute of an object modeled as a 
 * subclass using the 'join' keyword, as BarPhysicalPluginIrShelf is a subclass of BarPhysicalPlugin. It requires
 * that the array be placed in a separate object modeled as a 'component'. Which this is. So this is a completely
 * unnecessary subclass created to circumvent the limitations of hibernate. 
 */
    public class BarPhyPluginIrShelfComponent
    {
        private BarPhyPluginIrShelf parentPlugin;  // the plugin to which this component belongs. 
        private IrShelfSensor[] sensors;// an array of sensors reflecting the state of the shelf. 

        public BarPhyPluginIrShelfComponent()
        {
            sensors = new IrShelfSensor[] { new IrShelfSensor(),  new IrShelfSensor()};
        }

        public BarPhyPluginIrShelfComponent(BarPhyPluginIrShelf pPlugin, IrShelfSensor[] pSensors)
        {
            parentPlugin = pPlugin;
            sensors = pSensors;
        }
        public BarPhyPluginIrShelf getParentPlugin()
        {
            return parentPlugin;
        }

        public void setParentPlugin(BarPhyPluginIrShelf pPlugin)
        {
            parentPlugin = pPlugin;
        }

        public IrShelfSensor[] getSensors()
        {
            return sensors;
        }

        public void setSensors(IrShelfSensor[] pSensors)
        {
            sensors = pSensors;
        }
    }
}
