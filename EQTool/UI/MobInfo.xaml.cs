using EQTool.Models;
using EQTool.Services;
using EQTool.ViewModels;
using EQTool.ViewModels.MobInfoComponents;

namespace EQTool.UI
{
    public partial class MobInfo : BaseSaveStateWindow
    {
        public MobInfo(MobInfoManagementViewModel mobInfoViewModel, EQToolSettings settings, EQToolSettingsLoad toolSettingsLoad, ConsoleViewModel consoleViewModel)
            : base(settings.MobWindowState, toolSettingsLoad, settings, consoleViewModel)
        {
            DataContext = mobInfoViewModel;
            InitializeComponent();
            base.Init();
        }
    }
}
