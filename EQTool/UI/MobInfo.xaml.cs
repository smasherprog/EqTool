using EQTool.Models;
using EQTool.Services;
using EQTool.ViewModels;
using EQTool.ViewModels.MobInfoComponents;

namespace EQTool.UI
{
    public partial class MobInfo : BaseSaveStateWindow
    {
        public MobInfo(MobInfoManagementViewModel mobInfoViewModel, EQToolSettings settings, EQToolSettingsLoad toolSettingsLoad)
            : base(settings.MobWindowState, toolSettingsLoad, settings)
        {
            DataContext = mobInfoViewModel;
            InitializeComponent();
            base.Init();
        }
    }
}
