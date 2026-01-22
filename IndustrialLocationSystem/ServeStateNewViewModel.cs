using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Messaging;
using NPOI.SS.Formula.Functions;
using ParamLib;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Controls;
using TsLib.ProcessControl.Process;
using static System.Net.Mime.MediaTypeNames;

namespace TsLib.ProcessControl.Communication
{
    public partial class ServeStateNewViewModel : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
    {
        [ObservableProperty]
        private ObservableCollection<CommShowData> commReceivelists;

        [ObservableProperty]
        private ObservableCollection<CommShowData> commSendLists;

        private System.Timers.Timer commStateUpdateTimer;

        public ObservableCollection<KeyValuePair<CommInfo, AbstractComm>> CommCollection { get; }

        public ServeStateNewViewModel()
        {
            commReceivelists=new ObservableCollection<CommShowData>();
            commSendLists=new ObservableCollection<CommShowData>();
            WeakReferenceMessenger.Default.Register<ReceiveMessage>(this, (r, m) =>
            {
                addReceive(m.Content);
            });
            WeakReferenceMessenger.Default.Register<SendMessage>(this, (r, m) =>
            {
                addSend(m.Content);
            });
            CommCollection = new ObservableCollection<KeyValuePair<CommInfo, AbstractComm>>(ProcessController.GetInstance().CommManager.DicComms.ToList());
            commStateUpdateTimer = new System.Timers.Timer(500);
            commStateUpdateTimer.AutoReset = true;
            commStateUpdateTimer.Enabled = true;
            commStateUpdateTimer.Elapsed += UpdateCommCollection;

        }

        public void StopTimer()
        {
            if (commStateUpdateTimer != null)
            {
                commStateUpdateTimer.Stop();
                commStateUpdateTimer.Dispose();
                commStateUpdateTimer = null;
            }
        }

        private void UpdateCommCollection(object? sender, System.Timers.ElapsedEventArgs e)
        {
            System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                CommCollection.Clear();
                foreach (var kvp in ProcessController.GetInstance().CommManager.DicComms)
                {
                    CommCollection.Add(kvp);
                }
            }));
        }

        private void addReceive(CommShowData comda)
        {
            System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                var data = this.CommReceivelists.Where(x => x.Address == comda.Address && x.Id == comda.Id).FirstOrDefault();
                if (data != null)
                {
                    data.Value = comda.Value;
                }
                else
                {
                    this.CommReceivelists.Add(comda);
                }
            }));
        }

        private void addSend(CommShowData comda)
        {

            System.Windows.Application.Current.Dispatcher.BeginInvoke(new Action(() =>
            {
                var data = this.CommSendLists.Where(x => x.Address == comda.Address && x.Id == comda.Id).FirstOrDefault();
                if (data != null)
                {
                    data.Value = comda.Value;
                }
                else
                {
                    this.CommSendLists.Add(comda);
                }
            }));
        }

    }


    
}
