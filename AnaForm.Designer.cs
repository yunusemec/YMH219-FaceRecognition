namespace FaceRecognition;

partial class AnaForm
{
    private System.ComponentModel.IContainer components = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing && components != null)
        {
            components.Dispose();
        }

        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        SuspendLayout();
        AutoScaleDimensions = new SizeF(7F, 15F);
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1000, 660);
        StartPosition = FormStartPosition.CenterScreen;
        Text = "YMH219 - Yüz Algılama ve Tanıma";
        ResumeLayout(false);
    }
}
