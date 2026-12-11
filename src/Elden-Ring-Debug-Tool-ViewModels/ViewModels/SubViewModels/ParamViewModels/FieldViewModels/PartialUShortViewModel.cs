using System.Threading.Tasks.Dataflow;
using static Erd_Tools.Models.Param;

namespace Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels
{
    public class PartialUShortViewModel : FieldViewModel
    {
        private PartialUShortField _partialUShortField { get; }
        public override object MinValue { get; }
        private ushort _maxValue { get; }
        public override object MaxValue => _maxValue;
        public override string StringValue => Value?.ToString() ?? "null";
        public override string InternalName => $"{_partialUShortField.InternalName} ({_maxValue})";
        private int _bitPosition  => _partialUShortField.BitPosition;
        private int _width  => _partialUShortField.Width;
        private int _typeSize => GetSize() * 8;
        public ushort? Value
        {
            get
            {
                if (ParamViewerViewModel.SelectedRow == null)
                    return null;

                return (ushort)((BitConverter.ToUInt16(Param.Bytes, Offset) >> _bitPosition) & _maxValue);
            }
            set
            {
                if (ParamViewerViewModel.SelectedRow == null || value == null)
                    return;

                if (value.Value > Convert.ToUInt16(MaxValue))
                {
                    OnPropertyChanged(nameof(Value));
                    return;
                }

                ushort mask = (ushort)(_maxValue << _bitPosition);
                ushort oldVal = BitConverter.ToUInt16(Param.Bytes, Offset);
                ushort val = (ushort)(oldVal & ~mask);
                val |= (ushort)(value.Value << _bitPosition);

                Param.Pointer.WriteUInt16(Offset, val);
                byte[] bytes = BitConverter.GetBytes(val); 
                Array.Copy(bytes, 0, Param.Bytes, Offset, bytes.Length);
            }
        }
        public PartialUShortViewModel(ParamViewViewModel paramViewerViewModel, PartialUShortField partialUShortField) : base(paramViewerViewModel, partialUShortField)
        {
            _partialUShortField = partialUShortField;
            _maxValue = (ushort)((1 << _width) - 1);
            MinValue = byte.MinValue;
            System.ComponentModel.PropertyChangedEventManager.AddHandler(paramViewerViewModel, ParamViewerViewModel_PropertyChanged, string.Empty);
        }
        private void ParamViewerViewModel_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ParamViewerViewModel.SelectedRow))
            {
                OnPropertyChanged(nameof(Value));
            }
        }
    }
}
