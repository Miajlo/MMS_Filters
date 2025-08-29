using ImageServiceLibrary.Models;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace _18623_Mihajlo_Dimitrijevic_Grupa4; 
public partial class SettingsForm : Form {
    public SettingsForm() {
        InitializeComponent();
        cbxPixelSizeMode.DataSource = Enum.GetValues(typeof(PixelSizeMode));
        nudPixelSizeModifier.Minimum = 1;       // always at least 1

        
        cbxPixelSizeMode.SelectedItem = PixelSizeMode.EXPONETNIAL;
        nudPixelSizeModifier.Minimum = 2; 
        nudPixelSizeModifier.Maximum = 10;
        nudPixelSizeModifier.Value = 2;   
        nudPixelSizeModifier.Increment = 1;
        nudPixelSizeModifier.DecimalPlaces = 0;

        
        cbxPixelSizeMode.SelectedIndexChanged += CbxPixelSizeMode_SelectedIndexChanged;

        UpdateNumericUpDownLimits();
    }

    // Event handler to adjust NumericUpDown when mode changes
    private void CbxPixelSizeMode_SelectedIndexChanged(object? sender, EventArgs e) {
        UpdateNumericUpDownLimits();
    }

    private void UpdateNumericUpDownLimits() {
        var mode = (PixelSizeMode)cbxPixelSizeMode.SelectedItem!;

        if (mode == PixelSizeMode.EXPONETNIAL) {
            nudPixelSizeModifier.Minimum = 2;  // or 1 if you want first pass to do something
        }
        else // INCREMENT
        {
            nudPixelSizeModifier.Minimum = 1;
        }

        // Ensure the current value is within the new limits
        if (nudPixelSizeModifier.Value < nudPixelSizeModifier.Minimum)
            nudPixelSizeModifier.Value = nudPixelSizeModifier.Minimum;
        else if (nudPixelSizeModifier.Value > nudPixelSizeModifier.Maximum)
            nudPixelSizeModifier.Value = nudPixelSizeModifier.Maximum;
    }
}
