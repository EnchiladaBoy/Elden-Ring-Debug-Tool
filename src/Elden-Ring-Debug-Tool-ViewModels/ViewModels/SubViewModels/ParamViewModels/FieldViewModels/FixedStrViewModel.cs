using System.Text;
using static Erd_Tools.Models.Param;

namespace Elden_Ring_Debug_Tool_ViewModels.ViewModels.SubViewModels
{
    public class FixedStrViewModel : FieldViewModel
    {
        private FixedStr _fixedStr;
        private Encoding _encoding;
        public override string StringValue => Value?.ToString() ?? "null";
        public string? Value
        {
            get
            {
                if (ParamViewerViewModel.SelectedRow == null)
                    return null;

                byte[] bytes = new byte[ByteLength];
                Array.Copy(Param.Bytes, Offset, bytes, 0, ByteLength);
                return _encoding.GetString(bytes).Replace("\0", "");
            }
            set
            {
                if (ParamViewerViewModel.SelectedRow == null || value == null)
                    return;

                string? input = value as string;
                if (input == null)
                    input = string.Empty;

                byte[] bytes = _encoding.GetBytes(input);
                if (bytes.Length > ByteLength)
                {
                    OnPropertyChanged(nameof(Value));
                    return;
                }

                byte[] buffer = new byte[ByteLength];
                Array.Copy(bytes, 0, buffer, 0, bytes.Length);

                Param.Pointer.WriteBytes(Offset, buffer);
                Array.Copy(buffer, 0, Param.Bytes, Offset, buffer.Length);
            }
        }

        /// <summary>
        /// Size of the field in bytes. The length in the definition counts characters, which are two bytes each
        /// in a wide string.
        /// </summary>
        private int ByteLength => ArrayLength * (_encoding.CodePage == Encoding.Unicode.CodePage ? 2 : 1);
        public FixedStrViewModel(ParamViewViewModel paramViewerViewModel, FixedStr fixedStr) : base(paramViewerViewModel, fixedStr)
        {
            _fixedStr = fixedStr;
            _encoding = _fixedStr.Encoding;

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
