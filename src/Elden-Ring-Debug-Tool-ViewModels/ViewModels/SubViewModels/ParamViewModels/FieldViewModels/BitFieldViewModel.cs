using static Erd_Tools.Models.Param;

namespace Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels
{
    public class BitFieldViewModel : FieldViewModel
    {
        private BitField _bitField; 
        private int _bitPosition;
        public override string StringValue
        {
            get
            {
                if (Value == null)
                    return "null";

                return (bool)Value ? "1 true On" : "0 false Off";
            }
        }

        public bool? Value
        {
            get => ParamViewerViewModel.SelectedRow != null ?  ((Param.Bytes[ByteOffset] & BitMask) != 0) : null;
            set
            {
                if (ParamViewerViewModel.SelectedRow == null || value == null)
                    return;

                byte paramValue = Param.Bytes[ByteOffset];
                if ((bool)value)
                    paramValue |= BitMask;
                else
                    paramValue &= (byte)~BitMask;

                Param.Pointer.WriteByte(ByteOffset, paramValue);
                Param.Bytes[ByteOffset] = paramValue;
            }
        }

        // The bit can be in any byte of a 16 or 32 bit field: bit 9 is bit 1 of the second byte
        private int ByteOffset => Offset + _bitPosition / 8;
        private byte BitMask => (byte)(1 << (_bitPosition % 8));

        public BitFieldViewModel(ParamViewViewModel paramViewerViewModel, BitField bitField) : base(paramViewerViewModel, bitField)
        {
            _bitField = bitField;
            _bitPosition = _bitField.BitPosition;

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
