using TuneShop.Core.Enums;

namespace TuneShop.Core.Parts
{
    public class Paint : CosmeticPart
    {
        private string _color = "";
        public required string Color
        {
            get => _color;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Paint needs a color.", nameof(value));
                _color = value.Trim();
            }
        }

        public required PaintFinish Finish { get; set; }

        public override PartCategory Category => PartCategory.Paint;

        public override string Describe()
        {
            return $"Paint: {Name}, {Color} ({Finish}), {Price:C}";
        }
    }
}
