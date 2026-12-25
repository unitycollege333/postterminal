using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Media;
using System.Windows.Forms;

namespace PostTerminal
{
    public class PostalService
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public decimal BasePrice { get; set; }
        public override string ToString() => $"{Code} — {Name}";
    }

    public class OrderItem
    {
        public PostalService Service { get; set; } = new PostalService();
        public int WeightGrams { get; set; }
        public decimal Price { get; set; }

        public override string ToString() =>
            $"{Service.Code} {Service.Name}, {WeightGrams} г — {Price:0} руб.";
    }

    public class Order
    {
        private readonly List<OrderItem> items = new List<OrderItem>();

        public int OrderNumber { get; private set; }
        public IReadOnlyList<OrderItem> Items => items;

        public void AddItem(PostalService service, int weightGrams)
        {
            decimal k = weightGrams >= 3000 ? 1.5m : 1m;
            items.Add(new OrderItem
            {
                Service = service,
                WeightGrams = weightGrams,
                Price = service.BasePrice * k
            });
        }

        public void RemoveItem(int index)
        {
            if (index >= 0 && index < items.Count)
                items.RemoveAt(index);
        }

        public decimal ComputeTotal() => items.Sum(x => x.Price);

        public int GenerateNextNumber()
        {
            OrderNumber++;
            return OrderNumber;
        }

        public void Clear() => items.Clear();
    }

    public class ServiceCatalog
    {
        private readonly List<PostalService> services = new List<PostalService>
        {
            new PostalService { Code = "101", Name = "Письмо простое", BasePrice = 80 },
            new PostalService { Code = "102", Name = "Письмо заказное", BasePrice = 140 },
            new PostalService { Code = "103", Name = "Посылка стандарт", BasePrice = 350 },
            new PostalService { Code = "104", Name = "Посылка экспресс", BasePrice = 550 },
            new PostalService { Code = "105", Name = "Бандероль заказная", BasePrice = 220 }
        };

        public PostalService? Find(string code) =>
            services.FirstOrDefault(s => s.Code == code);
    }

    public interface IPayment
    {
        bool Pay(decimal amount);
    }

    public class CardPayment : IPayment
    {
        public bool Pay(decimal amount) => true;
    }

    public class CashPayment : IPayment
    {
        public bool Pay(decimal amount) => true;
    }

    public class AudioNotifier
    {
        public void PlayBeep() => Play("beep.wav", false);
        public void PlayReady() => Play("ready.wav", true);
        public void PlayError() => Play("error.wav", false);

        private void Play(string fileName, bool sync)
        {
            try
            {
                string path = Path.Combine("media", fileName);
                if (File.Exists(path))
                {
                    using (var player = new SoundPlayer(path))
                    {
                        if (sync) player.PlaySync();
                        else player.Play();
                    }
                }
                else
                {
                    Console.Beep();
                }
            }
            catch
            {
                Console.Beep();
            }
        }
    }

    public class AnimationManager
    {
        private readonly PictureBox pic;
        private int tick;
        private Action? onComplete;

        public bool Active { get; private set; }

        public AnimationManager(PictureBox pictureBox)
        {
            pic = pictureBox;
        }

        public void StartBrewingAnim(Action complete)
        {
            Active = true;
            tick = 0;
            onComplete = complete;
            if (pic != null) pic.BackColor = Color.Orange;
        }

        public void Tick()
        {
            if (!Active) return;

            tick++;
            if (pic != null)
                pic.BackColor = tick % 2 == 0 ? Color.Orange : Color.DarkOrange;

            if (tick >= 15)
            {
                Active = false;
                onComplete?.Invoke();
            }
        }
    }

    public class InstructionViewer
    {
        private readonly RichTextBox rtf;
        private bool isVisible = false;

        public InstructionViewer(RichTextBox box)
        {
            rtf = box;
            rtf.BorderStyle = BorderStyle.FixedSingle;
            rtf.BackColor = Color.White;
            rtf.Font = new Font("Segoe UI", 10);
        }

        public void LoadDocument(string fileName)
        {
            string[] candidates = new[]
            {
                Path.Combine("help", fileName),
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "help", fileName),
                Path.Combine(Directory.GetCurrentDirectory(), "help", fileName),
                Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "..", "help", fileName)
            };

            foreach (var path in candidates)
            {
                if (File.Exists(path))
                {
                    rtf.Text = File.ReadAllText(path);
                    return;
                }
            }

            if (fileName.Contains("instruction"))
            {
                rtf.Text =
                    "ИНСТРУКЦИЯ ПОЛЬЗОВАТЕЛЯ\r\n\r\n" +
                    "1. Введите код услуги (101–105).\r\n" +
                    "2. Выберите вес: до 1 кг или до 3 кг.\r\n" +
                    "3. Нажмите «Добавить» или Enter.\r\n" +
                    "4. Удалить позицию: выбрать в списке и нажать «Удалить» или Delete.\r\n" +
                    "5. Оплатить: кнопка «Оплатить».\r\n" +
                    "6. F1 — справка, Esc — закрыть справку / отменить заказ.\r\n" +
                    "7. «+» — вес 3 кг для выбранной позиции.";
            }
            else
            {
                rtf.Text =
                    "ТАРИФЫ И УСЛУГИ «НАЦИОНАЛЬНАЯ ПОЧТА»\r\n\r\n" +
                    "101 — Письмо простое — от 80 руб.\r\n" +
                    "102 — Письмо заказное — от 140 руб.\r\n" +
                    "103 — Посылка стандарт — от 350 руб.\r\n" +
                    "104 — Посылка экспресс — от 550 руб.\r\n" +
                    "105 — Бандероль заказная — от 220 руб.\r\n\r\n" +
                    "При весе до 3 кг стоимость умножается на 1.5.";
            }
        }

        public void ToggleHelp(string fileName)
        {
            if (isVisible)
            {
                rtf.Visible = false;
                isVisible = false;
                return;
            }

            LoadDocument(fileName);
            rtf.Visible = true;
            rtf.BringToFront();
            isVisible = true;
        }
    }

    public class OrderController
    {
        public Order CurrentOrder { get; } = new Order();
        public ServiceCatalog Catalog { get; } = new ServiceCatalog();
        public AudioNotifier Audio { get; } = new AudioNotifier();

        public bool AddServiceByCode(string code, int weightGrams)
        {
            var service = Catalog.Find(code);
            if (service == null)
            {
                Audio.PlayError();
                return false;
            }

            CurrentOrder.AddItem(service, weightGrams);
            Audio.PlayBeep();
            return true;
        }

        public void RemoveItem(int index) => CurrentOrder.RemoveItem(index);

        public void IncreaseWeight(int index)
        {
            if (index < 0 || index >= CurrentOrder.Items.Count) return;

            var item = CurrentOrder.Items[index];
            item.WeightGrams = 3000;
            item.Price = item.Service.BasePrice * 1.5m;
        }

        public void CancelOrder() => CurrentOrder.Clear();
    }
}