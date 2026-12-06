// GPL-3.0-or-later.
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
namespace NtscStudio {
    static class StudioTheme {
        [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int attribute,ref int value,int size);
        public static readonly Color Accent=Color.FromArgb(94,221,193);
        static readonly Color Background=Color.FromArgb(20,25,33),Panel=Color.FromArgb(27,34,44),Field=Color.FromArgb(36,46,59),Text=Color.FromArgb(224,233,238);
        public static void Apply(Control control) {
            control.BackColor=control is TabPage?Panel:Background;control.ForeColor=Text;
            var form=control as Form;if(form!=null)form.HandleCreated+=(s,e)=>{try{int dark=1;DwmSetWindowAttribute(form.Handle,20,ref dark,4);}catch{}};
            var button=control as Button;
            if(button!=null){button.FlatStyle=FlatStyle.Flat;button.FlatAppearance.BorderSize=0;button.BackColor=Field;button.FlatAppearance.MouseOverBackColor=Color.FromArgb(49,79,85);button.Padding=new Padding(4);}
            var combo=control as ComboBox;if(combo!=null){combo.FlatStyle=FlatStyle.Flat;combo.BackColor=Field;combo.DrawMode=DrawMode.OwnerDrawFixed;combo.DrawItem+=(s,e)=>{using(var brush=new SolidBrush(Field))e.Graphics.FillRectangle(brush,e.Bounds);if(e.Index>=0)TextRenderer.DrawText(e.Graphics,Convert.ToString(combo.Items[e.Index]),combo.Font,e.Bounds,Text,TextFormatFlags.VerticalCenter|TextFormatFlags.Left);};}
            if(control is TextBox||control is NumericUpDown)control.BackColor=Field;
            if(control is PictureBox)control.BackColor=Color.FromArgb(9,13,19);
            var tabs=control as TabControl;
            if(tabs!=null){tabs.DrawMode=TabDrawMode.OwnerDrawFixed;tabs.ItemSize=new Size(68,34);tabs.SizeMode=TabSizeMode.Fixed;
                tabs.DrawItem+=(s,e)=>{bool selected=e.Index==tabs.SelectedIndex;using(var brush=new SolidBrush(selected?Field:Background))e.Graphics.FillRectangle(brush,e.Bounds);
                    TextRenderer.DrawText(e.Graphics,tabs.TabPages[e.Index].Text,tabs.Font,e.Bounds,selected?Accent:Text,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);};}
            foreach(Control child in control.Controls)Apply(child);
        }
    }
}
