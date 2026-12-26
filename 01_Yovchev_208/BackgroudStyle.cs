using System.Drawing;

namespace _01_Yovchev_208
{
    public class BackgroudStyle : FillStyle
    {
        public BackgroudStyle(Brush background) : base(background, allowHatching: false)
        {
            Text = "Background Style";
        }
    }
}
