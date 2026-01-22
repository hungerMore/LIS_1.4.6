using CommunityToolkit.Mvvm.ComponentModel;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TsLib
{
    public partial class CommShowData : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
    {
        [ObservableProperty]
        private string id;

        [ObservableProperty]
        private string address;

        [ObservableProperty]
        private string value;

        public CommShowData(string id, string address, string value)
        {
            Id = id;
            Address = address;
            Value = value;
        }
    }

    public class SendMessage
    {
        public CommShowData Content { get; set; }
        public SendMessage(CommShowData content)
        {
            Content = content;
        }
    }

    public class ReceiveMessage
    {
        public CommShowData Content { get; set; }
        public ReceiveMessage(CommShowData content)
        {
            Content = content;
        }
    }
}
