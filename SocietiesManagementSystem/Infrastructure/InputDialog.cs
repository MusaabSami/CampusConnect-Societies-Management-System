using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace SocietiesManagementSystem.Infrastructure
{
    internal sealed class InputDialog : Form
    {
        private readonly Dictionary<string, Control> _controls = new Dictionary<string, Control>();

        // Converts all dialog controls into a simple key/value collection for callers.
        public IReadOnlyDictionary<string, string> Values
        {
            get
            {
                return _controls.ToDictionary(
                    item => item.Key,
                    item => item.Value is DateTimePicker picker
                        ? picker.Value.ToString("yyyy-MM-dd HH:mm:ss")
                        : item.Value.Text);
            }
        }

        // Builds a reusable modal form from a list of field definitions.
        public InputDialog(string title, params Field[] fields)
        {
            Text = title;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 10F);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            Width = 520;
            Height = Math.Max(220, 95 + (fields.Length * 54));

            var panel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14),
                ColumnCount = 2,
                RowCount = fields.Length + 1
            };
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            Controls.Add(panel);

            for (var i = 0; i < fields.Length; i++)
            {
                var field = fields[i];
                panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
                panel.Controls.Add(new Label
                {
                    Text = field.Label,
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleLeft
                }, 0, i);

                Control input;
                // Select the correct WinForms input control based on the field type.
                if (field.Kind == FieldKind.DateTime)
                {
                    input = new DateTimePicker
                    {
                        Format = DateTimePickerFormat.Custom,
                        CustomFormat = "yyyy-MM-dd HH:mm",
                        Value = DateTime.TryParse(field.Value, out var dt) ? dt : DateTime.Now.AddDays(7),
                        Dock = DockStyle.Fill
                    };
                }
                else if (field.Kind == FieldKind.Multiline)
                {
                    input = new TextBox
                    {
                        Text = field.Value ?? string.Empty,
                        Multiline = true,
                        ScrollBars = ScrollBars.Vertical,
                        Dock = DockStyle.Fill
                    };
                }
                else if (field.Kind == FieldKind.Password)
                {
                    input = new TextBox
                    {
                        Text = field.Value ?? string.Empty,
                        UseSystemPasswordChar = true,
                        Dock = DockStyle.Fill
                    };
                }
                else
                {
                    input = new TextBox
                    {
                        Text = field.Value ?? string.Empty,
                        Dock = DockStyle.Fill
                    };
                }

                _controls[field.Key] = input;
                panel.Controls.Add(input, 1, i);
            }

            var buttons = new FlowLayoutPanel
            {
                FlowDirection = FlowDirection.RightToLeft,
                Dock = DockStyle.Fill
            };
            var ok = new Button { Text = "Save", DialogResult = DialogResult.OK, Width = 96, Height = 34 };
            var cancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Width = 96, Height = 34 };
            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);
            panel.Controls.Add(buttons, 0, fields.Length);
            panel.SetColumnSpan(buttons, 2);
            AcceptButton = ok;
            CancelButton = cancel;
        }

        public sealed class Field
        {
            // Describes one dynamic field that should appear in the dialog.
            public Field(string key, string label, string value = "", FieldKind kind = FieldKind.Text)
            {
                Key = key;
                Label = label;
                Value = value;
                Kind = kind;
            }

            public string Key { get; }
            public string Label { get; }
            public string Value { get; }
            public FieldKind Kind { get; }
        }

        public enum FieldKind
        {
            Text,
            Password,
            DateTime,
            Multiline
        }
    }
}
