using System.ComponentModel;
using static Erd_Tools.Models.Param;

namespace Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels
{
    public class PartialUintViewModel : FieldViewModel
    {
        private PartialUIntField _partialUIntField { get; }
        public override object MinValue { get; }
        private uint _maxValue { get; }
        public override object MaxValue => _maxValue;
        public override string StringValue => Value?.ToString() ?? "null";
        public override string InternalName => $"{_partialUIntField.InternalName} ({_maxValue})";
        private int _bitPosition  => _partialUIntField.BitPosition;
        private int _width  => _partialUIntField.Width;
        private int _typeSize => GetSize() * 8;
        public uint? Value
        {
            get
            {
                if (ParamViewerViewModel.SelectedRow == null)
                    return null;

                return (BitConverter.ToUInt32(Param.Bytes, Offset) >> _bitPosition) & _maxValue;
            }
            set
            {
                if (ParamViewerViewModel.SelectedRow == null || value == null)
                    return;

                if (value.Value > Convert.ToUInt32(MaxValue))
                {
                    OnPropertyChanged(nameof(Value));
                    return;
                }

                uint mask = (_maxValue << _bitPosition);
                uint oldVal = BitConverter.ToUInt32(Param.Bytes, Offset);
                uint val = oldVal & ~mask;
                val |= value.Value << _bitPosition;

                Param.Pointer.WriteUInt32(Offset, val);
                byte[] bytes = BitConverter.GetBytes(val);
                Array.Copy(bytes, 0, Param.Bytes, Offset, bytes.Length);
            }
        }
        public PartialUintViewModel(ParamViewViewModel paramViewerViewModel, PartialUIntField partialUIntField) : base(paramViewerViewModel, partialUIntField)
        {
            _partialUIntField = partialUIntField;
            _maxValue = (uint)((1 << _width) - 1);
            MinValue = byte.MinValue;
            System.ComponentModel.PropertyChangedEventManager.AddHandler(paramViewerViewModel, ParamViewerViewModel_PropertyChanged, string.Empty);
        }
        private void ParamViewerViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == nameof(ParamViewerViewModel.SelectedRow))
            {
                OnPropertyChanged(nameof(Value));
            }
        }
    }
}
