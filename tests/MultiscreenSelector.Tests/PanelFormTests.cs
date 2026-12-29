using System.Drawing;
using System.Runtime.InteropServices;

namespace MultiscreenSelector.Tests;

public class PanelFormTests
{
    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr icon);

    [Fact] public void TryToBitmap_NullIcon_ReturnsNull() => Assert.Null(PanelForm.TryToBitmap(null, 16));

    [Fact] public void TryToBitmap_ValidIcon_HasRequestedSize()
    {
        using var bitmap = PanelForm.TryToBitmap(SystemIcons.Application, 24);
        Assert.Equal(new Size(24, 24), bitmap!.Size);
    }

    [Fact] public void TryToBitmap_DestroyedHandle_ReturnsNull()
    {
        using var source = new Bitmap(16, 16);
        IntPtr handle = source.GetHicon();
        var icon = Icon.FromHandle(handle);
        Assert.True(DestroyIcon(handle));
        Assert.Null(PanelForm.TryToBitmap(icon, 16));
    }
}
