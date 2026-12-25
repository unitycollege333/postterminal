using System;
using System.Drawing;
using System.Windows.Forms;

namespace PostTerminal
{
    public class MainForm : Form
    {
        private readonly ListBox lbOrder = new ListBox();
        private readonly TextBox tbCode = new TextBox();
        private readonly RadioButton rbSmall = new RadioButton { Text = "до 1 кг", Checked = true };
        private readonly RadioButton rbLarge = new RadioButton { Text = "до 3 кг" };
        private readonly Label lblTotal = new Label();
        private readonly Label lblStatus = new Label();

        private readonly Button btnAdd = new Button { Text = "Добавить" };
        private readonly Button btnRemove = new Button { Text = "Удалить" };
        private readonly Button btnPay = new Button { Text = "Оплатить" };
        private readonly Button btnHelp = new Button { Text = "Тарифы и справка" };

        private readonly PictureBox picHint = new PictureBox();
        private readonly RichTextBox rtfDoc = new RichTextBox { Visible = false };
        private readonly System.Windows.Forms.Timer tmrAnimation = new System.Windows.Forms.Timer { Interval = 200 };

        private readonly OrderController controller = new OrderController();
        private readonly AnimationManager animManager;
        private readonly InstructionViewer helpViewer;

        public MainForm()
        {
            Text = "Терминал отправлений «Национальная почта»";
            Width = 1000;
            Height = 760;
            KeyPreview = true;

            animManager = new AnimationManager(picHint);
            helpViewer = new InstructionViewer(rtfDoc);

            BuildUi();
            WireEvents();
            UpdateOrderView();
        }

        private void BuildUi()
        {
            var lblTitle = new Label
            {
                Text = "НАЦИОНАЛЬНАЯ ПОЧТА — терминал отправлений",
                Left = 20,
                Top = 15,
                Width = 900,
                Height = 30,
                Font = new Font("Segoe UI", 14, FontStyle.Bold)
            };

            var lblCode = new Label
            {
                Text = "Код услуги (101–105):",
                Left = 20,
                Top = 60,
                Width = 180
            };

            tbCode.Left = 200;
            tbCode.Top = 55;
            tbCode.Width = 120;

            rbSmall.Left = 340;
            rbSmall.Top = 55;
            rbSmall.Width = 100;

            rbLarge.Left = 450;
            rbLarge.Top = 55;
            rbLarge.Width = 100;

            btnAdd.Left = 570;
            btnAdd.Top = 50;
            btnAdd.Width = 120;
            btnAdd.Height = 35;

            btnRemove.Left = 700;
            btnRemove.Top = 50;
            btnRemove.Width = 120;
            btnRemove.Height = 35;

            btnPay.Left = 570;
            btnPay.Top = 95;
            btnPay.Width = 250;
            btnPay.Height = 45;

            btnHelp.Left = 20;
            btnHelp.Top = 95;
            btnHelp.Width = 200;
            btnHelp.Height = 35;

            lbOrder.Left = 20;
            lbOrder.Top = 150;
            lbOrder.Width = 500;
            lbOrder.Height = 250;

            lblTotal.Left = 540;
            lblTotal.Top = 150;
            lblTotal.Width = 400;
            lblTotal.Height = 40;
            lblTotal.Font = new Font("Segoe UI", 14, FontStyle.Bold);

            lblStatus.Left = 540;
            lblStatus.Top = 200;
            lblStatus.Width = 400;
            lblStatus.Height = 60;

            picHint.Left = 540;
            picHint.Top = 270;
            picHint.Width = 400;
            picHint.Height = 120;
            picHint.BackColor = Color.Orange;

            rtfDoc.Left = 20;
            rtfDoc.Top = 410;
            rtfDoc.Width = 920;
            rtfDoc.Height = 230;

            Controls.AddRange(new Control[]
            {
                lblTitle, lblCode, tbCode, rbSmall, rbLarge,
                btnAdd, btnRemove, btnPay, btnHelp,
                lbOrder, lblTotal, lblStatus, picHint, rtfDoc
            });
        }

        private void WireEvents()
        {
            btnAdd.Click += btnAdd_Click;
            btnRemove.Click += btnRemove_Click;
            btnPay.Click += btnPay_Click;
            btnHelp.Click += btnHelp_Click;
            tbCode.KeyPress += tbCode_KeyPress;
            KeyDown += MainForm_KeyDown;

            tmrAnimation.Tick += (s, e) =>
            {
                animManager.Tick();
                if (!animManager.Active) tmrAnimation.Stop();
            };
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            string code = tbCode.Text.Trim();
            int weight = rbLarge.Checked ? 3000 : 1000;

            if (controller.AddServiceByCode(code, weight))
            {
                UpdateOrderView();
                lblStatus.Text = "Услуга добавлена в заказ";
                tbCode.Clear();
            }
            else
            {
                lblStatus.Text = "Неверный код услуги. Проверьте код 101–105.";
            }
        }

        private void btnRemove_Click(object sender, EventArgs e)
        {
            if (lbOrder.SelectedIndex < 0)
            {
                lblStatus.Text = "Выберите позицию для удаления";
                return;
            }

            controller.RemoveItem(lbOrder.SelectedIndex);
            UpdateOrderView();
            lblStatus.Text = "Позиция удалена";
        }

        private void btnPay_Click(object sender, EventArgs e)
        {
            if (controller.CurrentOrder.Items.Count == 0)
            {
                controller.Audio.PlayError();
                lblStatus.Text = "Заказ пуст! Добавьте отправление.";
                return;
            }

            btnPay.Enabled = false;
            lblStatus.Text = "Оплата принята. Отправление оформляется...";

            animManager.StartBrewingAnim(() =>
            {
                int num = controller.CurrentOrder.GenerateNextNumber();
                controller.Audio.PlayReady();

                MessageBox.Show(
                    $"Заказ №{num} принят. Трек-номер: NP-{num:000000}",
                    "Национальная почта"
                );

                controller.CurrentOrder.Clear();
                UpdateOrderView();
                lblStatus.Text = "Готов к новому отправлению";
                btnPay.Enabled = true;
            });

            tmrAnimation.Start();
        }

        private void btnHelp_Click(object sender, EventArgs e)
        {
            helpViewer.ToggleHelp("composition.txt");
            lblStatus.Text = rtfDoc.Visible ? "Открыта справка. Esc — закрыть" : "Справка закрыта";
        }

        private void tbCode_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (!char.IsDigit(e.KeyChar) && e.KeyChar != (char)Keys.Back)
                e.Handled = true;
        }

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Enter:
                    btnAdd.PerformClick();
                    e.Handled = true;
                    break;

                case Keys.Delete:
                    btnRemove.PerformClick();
                    e.Handled = true;
                    break;

                case Keys.F1:
                    helpViewer.ToggleHelp("instruction.txt");
                    e.Handled = true;
                    break;

                case Keys.Escape:
                    if (rtfDoc.Visible)
                    {
                        rtfDoc.Visible = false;
                    }
                    else
                    {
                        controller.CancelOrder();
                        UpdateOrderView();
                        lblStatus.Text = "Заказ отменён";
                    }
                    e.Handled = true;
                    break;

                case Keys.Add:
                    if (lbOrder.SelectedIndex >= 0)
                    {
                        controller.IncreaseWeight(lbOrder.SelectedIndex);
                        UpdateOrderView();
                    }
                    e.Handled = true;
                    break;
            }
        }

        private void UpdateOrderView()
        {
            lbOrder.Items.Clear();

            foreach (var item in controller.CurrentOrder.Items)
                lbOrder.Items.Add(item);

            lblTotal.Text = $"Итого: {controller.CurrentOrder.ComputeTotal():0} руб.";
        }
    }
}