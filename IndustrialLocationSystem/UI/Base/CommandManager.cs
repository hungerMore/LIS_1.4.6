using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;

namespace IndustrialLocationSystem.UI.Base
{
    public class CommandManager
    {
        public static RoutedCommand Menu_DeleteBtnCommand = new RoutedCommand();
        public static RoutedCommand Menu_ItemOnSelectedCommand = new RoutedCommand();
        public static RoutedCommand Menu_AddItemCommand = new RoutedCommand();

    }

}
