using CommunityToolkit.Mvvm.ComponentModel;
using System.Collections.Generic;
using System.Collections.ObjectModel;

namespace IndustrialLocationSystem.CSharpScript
{
    public partial class CSharpScriptViewModel : ObservableObject
    {
        public ObservableCollection<result> BuildResultList { get; } = new ObservableCollection<result>();
        public List<string> RunTypeList { get; } = new List<string>() { "Release", "Debug" };

        [ObservableProperty]
        public int? runTypeIndex;
    }

    public class result
    {
        public string Location { get; set; }
        public string Message { get; set; }

    }
}
