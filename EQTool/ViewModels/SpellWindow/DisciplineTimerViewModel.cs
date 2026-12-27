namespace EQTool.ViewModels.SpellWindow
{
    // An active discipline. These always live in the Custom Timer group, whoever used the discipline,
    // so IsYou remembers whether it is the player's own: only those end on a "worn off" message or a camp.
    public class DisciplineTimerViewModel : TimerViewModel
    {
        public bool IsYou { get; set; }
    }
}
