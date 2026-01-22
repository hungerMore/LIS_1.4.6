using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;

namespace IndustrialLocationSystem.AssetsUI
{
    public class DataColour
    {
        public void LightColour(string str)
        {
            var materialDesignPaper = Application.Current.Resources.MergedDictionaries;
            for (int i = 0; i < materialDesignPaper.Count; i++)
            {
                foreach (var item in materialDesignPaper[i].Keys)
                {
                    string colour = item.ToString();
                    if (colour == "MaterialDesignPaper")
                    {
                        materialDesignPaper[i][item] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(str));
                    }
                }
            }
        }

        public void DarkColour(string str) 
        {
            var materialDesignPaper = Application.Current.Resources.MergedDictionaries;
            for (int i = 0; i < materialDesignPaper.Count; i++)
            {
                foreach (var item in materialDesignPaper[i].Keys)
                {
                    string colour = item.ToString();
                    if (colour == "MaterialDesignPaper")
                    {
                        materialDesignPaper[i][item] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(str));
                    }
                }
            }
        } 
    }
}
