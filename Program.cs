using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Media;

namespace Lab4
{
    public class Ex
    {
        private const int BoardSize = 8;
        private const int ImageWidth = 120;
        private const int ImageHeight = 60;
        private const string ErrorSound = "hi-hi-hi-ha-clash-royale.mp3";
        private const string AuthorSound = "draka-neizbezhna.mp3";

        private static readonly StringBuilder Row = new StringBuilder(8192);
        private static MediaPlayer  player;

        static int PokazatMenu(string[] punkty)
        {
            int vybran = 0;
            bool menuOtkruto = true;

            while (menuOtkruto)
            {
                Console.Clear();
                Console.WriteLine("Управление: стрелки вверх/вниз, Enter — выбрать");
                Console.WriteLine();

                for (int i = 0; i < punkty.Length; i++)
                {
                    if (i == vybran)
                    {
                        Console.BackgroundColor = ConsoleColor.DarkBlue;
                        Console.ForegroundColor = ConsoleColor.White;
                    }

                    Console.WriteLine(" " + punkty[i]);
                    Console.ResetColor();
                }

                ConsoleKey klavisha = Console.ReadKey(true).Key;

                if (klavisha == ConsoleKey.UpArrow)
                    vybran = (vybran - 1 + punkty.Length) % punkty.Length;
                else if (klavisha == ConsoleKey.DownArrow)
                    vybran = (vybran + 1) % punkty.Length;
                else if (klavisha == ConsoleKey.Enter)
                    menuOtkruto = false;
            }

            return vybran;
        }

        static string? NaytiFayl(string imyaFayla)
        {
            string[] katalogi =
            {
                AppContext.BaseDirectory,
                Directory.GetCurrentDirectory()
            };

            foreach (var katalog in katalogi)
            {
                string put = Path.Combine(katalog, imyaFayla);
                if (File.Exists(put))
                    return put;
            }

            return null;
        }

        static void ProigratMp3(string imyaFayla)
        {
            string? put = NaytiFayl(imyaFayla);
            if (put == null)
                return;

            try
            {
                if (player != null)
                    player.Close();
                player = new MediaPlayer { Volume = 1.0 };
                player.Open(new Uri(put));
                player.Play();
            }
            catch (Exception)
            {
                player = null;
            }
        }

        static byte[] ProchitatPikseli(Bitmap bitmap)
        {
            int shirina = bitmap.Width;
            int vysota = bitmap.Height;
            byte[] pikseli = new byte[shirina * vysota * 4];

            BitmapData dannye = bitmap.LockBits(
                new Rectangle(0, 0, shirina, vysota),
                ImageLockMode.ReadOnly,
            System.Drawing.Imaging.PixelFormat.Format32bppArgb);

            try
            {
                long nachalo = dannye.Scan0.ToInt64();
                for (int y = 0; y < vysota; y++)
                {
                    long stroka = dannye.Stride >= 0
                        ? nachalo + (long)y * dannye.Stride
                        : nachalo + (long)(vysota - 1 - y) * -dannye.Stride;

                    Marshal.Copy(new IntPtr(stroka), pikseli, y * shirina * 4, shirina * 4);
                }
            }
            finally
            {
                bitmap.UnlockBits(dannye);
            }

            return pikseli;
        }

        static void PokazatKartinku(string imyaFayla)
        {
            string? put = NaytiFayl(imyaFayla);
            if (put == null)
            {
                Console.WriteLine("Файл изображения не найден. Положите " + imyaFayla + " рядом с приложением.");
                return;
            }

            if (OperatingSystem.IsWindows())
                Console.OutputEncoding = Encoding.UTF8;

            bool kursorSknit = false;
            if (!Console.IsOutputRedirected)
            {
                try
                {
                    Console.CursorVisible = false;
                    kursorSknit = true;
                }
                catch (IOException) { }
            }

            try
            {
                using Bitmap bmp = new Bitmap(put);
                double koeff = Math.Min((double)ImageWidth / bmp.Width, (double)ImageHeight / bmp.Height);
                int novayaShirina = Math.Max(1, (int)(bmp.Width * koeff));
                int novayaVysota = Math.Max(2, ((int)(bmp.Height * koeff) + 1) / 2 * 2);

                using Bitmap umenshennaya = new Bitmap(bmp, novayaShirina, novayaVysota);
                byte[] pikseli = ProchitatPikseli(umenshennaya);

                int otstup = 0;
                if (!Console.IsOutputRedirected)
                {
                    try
                    {
                        otstup = Math.Max(0, (Console.WindowWidth - novayaShirina) / 2);
                    }
                    catch (IOException) { }
                }

                string probely = otstup > 0 ? new string(' ', otstup) : string.Empty;

                for (int y = 0; y < novayaVysota; y += 2)
                {
                    Row.Clear();
                    if (otstup > 0)
                        Row.Append(probely);

                    for (int x = 0; x < novayaShirina; x++)
                    {
                        int verhniy = (y * novayaShirina + x) * 4;
                        int nizhniy = (y + 1 < novayaVysota) ? ((y + 1) * novayaShirina + x) * 4 : verhniy;

                        Row.Append("\x1b[38;2;")
                           .Append(pikseli[verhniy + 2]).Append(';')
                           .Append(pikseli[verhniy + 1]).Append(';')
                           .Append(pikseli[verhniy]).Append('m')
                           .Append("\x1b[48;2;")
                           .Append(pikseli[nizhniy + 2]).Append(';')
                           .Append(pikseli[nizhniy + 1]).Append(';')
                           .Append(pikseli[nizhniy]).Append('m')
                           .Append('\u2580');
                    }

                    Row.Append("\x1b[0m");
                    Console.WriteLine(Row.ToString());
                }
            }
            finally
            {
                if (kursorSknit)
                {
                    try { Console.CursorVisible = true; }
                    catch (IOException) { }
                }
            }
        }

        static void NapisatPoCentru(string tekst)
        {
            int otstup = 0;
            if (!Console.IsOutputRedirected)
            {
                try
                {
                    otstup = Math.Max(0, (Console.WindowWidth - tekst.Length) / 2);
                }
                catch (IOException) { }
            }

            Console.WriteLine(otstup > 0 ? new string(' ', otstup) + tekst : tekst);
        }

        static double VvestiChislo(string podskazka)
        {
            bool chisloVvedeno = false;
            double chislo = 0;

            while (!chisloVvedeno)
            {
                Console.Write(podskazka);
                string? vvod = Console.ReadLine();
                if (double.TryParse(vvod, out chislo))
                    chisloVvedeno = true;
                else
                {
                    ProigratMp3(ErrorSound);
                    Console.WriteLine("вы ввели бяку-каку, попробуйте еще раз");
                }
            }

            return chislo;
        }

        static int VvestiDlinuMassiva()
        {
            bool dlinaVvedena = false;
            int dlina = 0;

            while (!dlinaVvedena)
            {
                Console.WriteLine("введите длину массива:");
                string? vvod = Console.ReadLine();

                if (int.TryParse(vvod, out dlina) && dlina > 0)
                    dlinaVvedena = true;
                else
                {
                    ProigratMp3(ErrorSound);
                    Console.WriteLine("вы ввели бяку-каку, попробуйте еще раз");
                }
            }

            return dlina;
        }

        static double VychislitFunktsiyu(double a, double b)
        {
            const double Pi = Math.PI;
            double j = Math.Sin(3 * Pi / 4 + a / 3);
            j *= j;

            double cosinusB = Math.Cos(b);
            if (cosinusB < 0)
                cosinusB = 0;

            return Math.Round(j + Math.Sqrt(cosinusB), 2);
        }

        static void IgraUgadayka(double pravilnyyOtvet)
        {
            int popytki = 3;
            bool otgadal = false;

            while (popytki > 0 && !otgadal)
            {
                Console.WriteLine("попыток осталось: " + popytki);
                double otvet = VvestiChislo("введите предполагаемый ответ: ");

                if (otvet == pravilnyyOtvet)
                {
                    Console.WriteLine("вы отгадали");
                    otgadal = true;
                }
                else
                {
                    popytki--;
                    if (popytki == 0)
                    {
                        Console.WriteLine("попыток не осталось(((");
                        Console.WriteLine("вы не отгадали");
                        Console.WriteLine("правильный ответ: " + pravilnyyOtvet);
                    }
                }
            }
        }

        static void OtgadayOtvet()
        {
            double a = VvestiChislo("введите число a: ") * Math.PI / 180;

            double b = 0;
            bool chisloBPodhodit = false;
            while (!chisloBPodhodit)
            {
                b = VvestiChislo("введите число b: ") * Math.PI / 180;
                if (Math.Cos(b) < -1e-12)
                {
                    ProigratMp3(ErrorSound);
                    Console.WriteLine("Math.Cos(b) < 0!!!");
                }
                else
                    chisloBPodhodit = true;
            }

            IgraUgadayka(VychislitFunktsiyu(a, b));
            Console.WriteLine("Нажмите любую клавишу...");
            Console.ReadKey();
        }

        static void PokazatAvtora()
        {
            Console.Clear();
            ProigratMp3(AuthorSound);
            Console.WriteLine();
            PokazatKartinku("pi.jpg.jpg");
            Console.WriteLine();
            NapisatPoCentru("Ворм Дмитрий Дмитриевич 6103-09.03.01D");
            Console.WriteLine();
            NapisatPoCentru("Нажмите любую клавишу...");
            Console.ReadKey(true);
        }

        static int[] SozdatMassiv(int dlina)
        {
            Random sluchay = new Random();
            int[] massiv = new int[dlina];
            for (int i = 0; i < dlina; i++)
                massiv[i] = sluchay.Next(-100, 101);
            return massiv;
        }

        static int[] SdelatKopiyu(int[] massiv)
        {
            return (int[])massiv.Clone();
        }

        static void VyvestiMassiv(int[] massiv)
        {
            if (massiv.Length > 10)
            {
                Console.WriteLine("Массивы не могут быть выведены на экран, так как длина массива больше 10");
                return;
            }

            Console.WriteLine(string.Join(" ", massiv));
        }

        static int[] SortirovkaGnomom(int[] massiv)
        {
            int i = 1;
            while (i < massiv.Length)
            {
                if (i == 0 || massiv[i - 1] <= massiv[i])
                    i++;
                else
                {
                    (massiv[i], massiv[i - 1]) = (massiv[i - 1], massiv[i]);
                    i--;
                }
            }

            return massiv;
        }

        static int[] SortirovkaPeremeshivaniem(int[] massiv)
        {
            int levaya = 0;
            int pravaya = massiv.Length - 1;

            while (levaya <= pravaya)
            {
                for (int i = levaya; i < pravaya; i++)
                {
                    if (massiv[i] > massiv[i + 1])
                        (massiv[i], massiv[i + 1]) = (massiv[i + 1], massiv[i]);
                }

                pravaya--;

                for (int i = pravaya; i > levaya; i--)
                {
                    if (massiv[i - 1] > massiv[i])
                        (massiv[i - 1], massiv[i]) = (massiv[i], massiv[i - 1]);
                }

                levaya++;
            }

            return massiv;
        }

        static void SortirovkaMassiva()
        {
            int dlina = VvestiDlinuMassiva();
            int[] ishodnyy = SozdatMassiv(dlina);
            int[] dlyaGnoma = SdelatKopiyu(ishodnyy);
            int[] dlyaPeremeshivaniya = SdelatKopiyu(ishodnyy);

            Console.WriteLine();
            Console.WriteLine("Массив до сортировки:");
            VyvestiMassiv(ishodnyy);

            Stopwatch chasy = new Stopwatch();

            chasy.Start();
            SortirovkaGnomom(dlyaGnoma);
            chasy.Stop();
            double vremyaGnoma = chasy.Elapsed.TotalMilliseconds;

            chasy.Restart();
            SortirovkaPeremeshivaniem(dlyaPeremeshivaniya);
            chasy.Stop();
            double vremyaPeremeshivaniya = chasy.Elapsed.TotalMilliseconds;

            Console.WriteLine();
            Console.WriteLine("Массив после гномьей сортировки:");
            VyvestiMassiv(dlyaGnoma);
            Console.WriteLine("Массив после сортировки перемешиванием:");
            VyvestiMassiv(dlyaPeremeshivaniya);

            Console.WriteLine();
            Console.WriteLine("Время гномьей сортировки: " + vremyaGnoma.ToString("F3") + " мс");
            Console.WriteLine("Время сортировки перемешиванием: " + vremyaPeremeshivaniya.ToString("F3") + " мс");

            if (vremyaGnoma < vremyaPeremeshivaniya)
                Console.WriteLine("Быстрее гномья сортировка");
            else if (vremyaPeremeshivaniya < vremyaGnoma)
                Console.WriteLine("Быстрее сортировка перемешиванием");
            else
                Console.WriteLine("Сортировки заняли одинаковое время");

            Console.WriteLine("Нажмите любую клавишу...");
            Console.ReadKey();
        }

        static bool EtoFigura(char kletka)
        {
            return kletka != '.';
        }

        static bool EtoBelaya(char kletka)
        {
            return kletka >= 'A' && kletka <= 'Z';
        }

        static bool SvoyaFigura(char kletka, bool belyyHod)
        {
            return EtoFigura(kletka) && EtoBelaya(kletka) == belyyHod;
        }

        static char SimvolFigury(char figura)
        {
            if (figura == 'K') return '♔';
            if (figura == 'R') return '♖';
            if (figura == 'N') return '♘';
            if (figura == 'P') return '♙';
            if (figura == 'k') return '♚';
            if (figura == 'r') return '♜';
            if (figura == 'n') return '♞';
            if (figura == 'p') return '♟';
            return '.';
        }

        static string NazvanieFigury(char figura)
        {
            if (figura == 'P' || figura == 'p') return "пешка";
            if (figura == 'R' || figura == 'r') return "ладья";
            if (figura == 'N' || figura == 'n') return "конь";
            if (figura == 'K' || figura == 'k') return "король";
            return "фигура";
        }

        static char[,] SozdatDosku()
        {
            // Двумерный массив: первый индекс — строка, второй — столбец.
            char[,] doska = new char[BoardSize, BoardSize];

            for (int i = 0; i < BoardSize; i++)
            {
                for (int j = 0; j < BoardSize; j++)
                    doska[i, j] = '.';
            }

            for (int j = 0; j < BoardSize; j++)
            {
                doska[1, j] = 'p';
                doska[6, j] = 'P';
            }

            doska[0, 0] = 'r'; doska[0, 1] = 'n'; doska[0, 4] = 'k'; doska[0, 6] = 'n'; doska[0, 7] = 'r';
            doska[7, 0] = 'R'; doska[7, 1] = 'N'; doska[7, 4] = 'K'; doska[7, 6] = 'N'; doska[7, 7] = 'R';

            return doska;
        }

        static void VyvestiDosku(char[,] doska)
        {
            Console.WriteLine("   a b c d e f g h");
            for (int i = 0; i < BoardSize; i++)
            {
                Console.Write(" " + (BoardSize - i) + " ");
                for (int j = 0; j < BoardSize; j++)
                    Console.Write(SimvolFigury(doska[i, j]) + " ");
                Console.WriteLine();
            }

            Console.WriteLine("   a b c d e f g h");
        }

        static bool KletkaKorrektna(string tekst)
        {
            if (tekst.Length != 2)
                return false;

            char bukva = tekst[0];
            char cifra = tekst[1];

            if (bukva < 'a' || bukva > 'h')
                return false;
            if (cifra < '1' || cifra > '8')
                return false;

            return true;
        }

        static int RazobratStroku(string tekst)
        {
            return BoardSize - (tekst[1] - '0');
        }

        static int RazobratStolbec(string tekst)
        {
            return tekst[0] - 'a';
        }

        static string[]? VvestiHod(string podskazka)
        {
            bool hodVveden = false;
            string[]? kletkiHoda = null;

            while (!hodVveden)
            {
                // Считываем введённую строку.
                Console.Write(podskazka);
                string? vvod = Console.ReadLine();

                // Пустой ввод или команда выхода возвращает в меню.
                if (vvod == null)
                    return null;

                if (vvod == "выход" || vvod == "exit" || vvod == "меню" || vvod == "q")
                    return null;

                // Проверяем формат хода: две клетки, разделённые одним пробелом.
                string[] chasti = new string[2];
                bool formatKorrektny = false;
                if (vvod.Length == 5)
                {
                    if (vvod[2] == ' ')
                    {
                        chasti[0] = vvod.Substring(0, 2);
                        chasti[1] = vvod.Substring(3, 2);
                        formatKorrektny = true;
                    }
                    else
                    {
                        ProigratMp3(ErrorSound);
                        Console.WriteLine("некорректный ввод: введите две клетки через один пробел, например e2 e4");
                    }
                }
                else
                {
                    ProigratMp3(ErrorSound);
                    Console.WriteLine("некорректный ввод: введите две клетки через один пробел, например e2 e4");
                }

                // Проверяем, что обе координаты обозначают клетки на доске.
                if (formatKorrektny)
                {
                    if (KletkaKorrektna(chasti[0]) && KletkaKorrektna(chasti[1]))
                    {
                        kletkiHoda = new string[2];
                        kletkiHoda[0] = chasti[0];
                        kletkiHoda[1] = chasti[1];
                        hodVveden = true;
                    }
                    else
                    {
                        ProigratMp3(ErrorSound);
                        Console.WriteLine("неверные координаты: используйте буквы a-h и цифры 1-8, например e2 e4");
                    }
                }
            }

            return kletkiHoda;
        }

        static bool PutSvoboden(char[,] doska, int stroka1, int stolbec1, int stroka2, int stolbec2)
        {
            // Определяем направление движения по строкам.
            int shagPoStrokam = 0;
            if (stroka2 > stroka1)
                shagPoStrokam = 1;
            else if (stroka2 < stroka1)
                shagPoStrokam = -1;

            // Определяем направление движения по столбцам.
            int shagPoStolbtsam = 0;
            if (stolbec2 > stolbec1)
                shagPoStolbtsam = 1;
            else if (stolbec2 < stolbec1)
                shagPoStolbtsam = -1;

            // Начинаем проверку со следующей клетки после исходной.
            int stroka = stroka1 + shagPoStrokam;
            int stolbec = stolbec1 + shagPoStolbtsam;

            // Проверяем все клетки до клетки назначения.
            while (stroka != stroka2 || stolbec != stolbec2)
            {
                if (doska[stroka, stolbec] != '.')
                    return false;

                // Переходим к следующей клетке на пути.
                stroka += shagPoStrokam;
                stolbec += shagPoStolbtsam;
            }

            // Путь свободен, если по дороге не встретились фигуры.
            return true;
        }

        static bool HodPoPravilam(char[,] doska, int stroka1, int stolbec1, int stroka2, int stolbec2)
        {
            char figura = doska[stroka1, stolbec1];
            // Считаем, на сколько клеток фигура смещается по каждой оси.
            int raznitsaStrok = Math.Abs(stroka2 - stroka1);
            int raznitsaStolbtsov = Math.Abs(stolbec2 - stolbec1);

            // Проверяем правило хода для фигуры на исходной клетке.
            switch (figura)
            {
                case 'R':
                case 'r':
                    // Ладья ходит прямо, если между клетками нет других фигур.
                    return (stroka1 == stroka2 || stolbec1 == stolbec2)
                        && PutSvoboden(doska, stroka1, stolbec1, stroka2, stolbec2);

                case 'N':
                case 'n':
                    // Конь ходит на две клетки в одном направлении и на одну в другом.
                    return (raznitsaStrok == 2 && raznitsaStolbtsov == 1)
                        || (raznitsaStrok == 1 && raznitsaStolbtsov == 2);

                case 'K':
                case 'k':
                    // Король перемещается на одну клетку в любом направлении.
                    return Math.Max(raznitsaStrok, raznitsaStolbtsov) == 1;

                case 'P':
                case 'p':
                    // Белая пешка движется вверх по доске, чёрная — вниз.
                    bool belyy = EtoBelaya(figura);
                    int napravlenie = belyy ? -1 : 1;
                    int startovayaStroka = belyy ? 6 : 1;

                    // Пешка ходит прямо на одну клетку или на две с начальной позиции.
                    if (stolbec1 == stolbec2)
                    {
                        if (doska[stroka2, stolbec2] != '.')
                            return false;

                        if (stroka2 - stroka1 == napravlenie)
                            return true;

                        return stroka1 == startovayaStroka
                            && stroka2 - stroka1 == 2 * napravlenie
                            && doska[stroka1 + napravlenie, stolbec2] == '.';
                    }

                    // По диагонали пешка ходит только для взятия чужой фигуры.
                    if (raznitsaStolbtsov == 1 && stroka2 - stroka1 == napravlenie)
                        return EtoFigura(doska[stroka2, stolbec2]) && EtoBelaya(doska[stroka2, stolbec2]) != belyy;

                    return false;

                default:
                    return false;
            }
        }

        static int[]? NaytiKorolya(char[,] doska, bool belyy)
        {
            char korol = belyy ? 'K' : 'k';
            for (int i = 0; i < BoardSize; i++)
            {
                for (int j = 0; j < BoardSize; j++)
                {
                    if (doska[i, j] == korol)
                    {
                        // Возвращаем координаты короля: сначала строка, затем столбец.
                        int[] koordinatyKorolya = new int[2];
                        koordinatyKorolya[0] = i;
                        koordinatyKorolya[1] = j;
                        return koordinatyKorolya;
                    }
                }
            }

            // Если короля на доске нет, возвращаем null.
            return null;
        }

        static bool KorolPodBoem(char[,] doska, bool belyyKorol) // Проверяет, атакует ли противник короля указанного цвета.
        {
            int[]? pozitsiyaKorolya = NaytiKorolya(doska, belyyKorol); // Находит координаты короля: строку и столбец.
            bool podBoem = false; // Пока атака на короля не обнаружена.

            for (int i = 0; i < BoardSize && pozitsiyaKorolya != null && !podBoem; i++) // Перебирает строки доски, пока король найден и атака не обнаружена.
            {
                for (int j = 0; j < BoardSize && !podBoem; j++) // Перебирает столбцы доски.
                {
                    char figura = doska[i, j]; // Получает фигуру на текущей клетке.
                    if (EtoFigura(figura) && EtoBelaya(figura) != belyyKorol) // Проверяет, что на клетке фигура противника.
                    {
                        // Проверяет, может ли эта фигура атаковать клетку, где стоит король.
                        if (HodPoPravilam(doska, i, j, pozitsiyaKorolya[0], pozitsiyaKorolya[1]))
                            podBoem = true; // Атака найдена.
                    }
                }
            }

            return podBoem; // Возвращает true, если король атакован, иначе false.
        }

        static bool HodBezShaha(char[,] doska, int stroka1, int stolbec1, int stroka2, int stolbec2)
        {
            char[,] kopiya = (char[,])doska.Clone();
            kopiya[stroka2, stolbec2] = kopiya[stroka1, stolbec1];
            kopiya[stroka1, stolbec1] = '.';
            return !KorolPodBoem(kopiya, EtoBelaya(doska[stroka1, stolbec1]));
        }

        static string ProveritHod(char[,] doska, int stroka1, int stolbec1, int stroka2, int stolbec2, bool belyyHod)
        {
            bool hodKorrektny = true;
            string prichina = string.Empty;

            // Сначала проверяем, что обе клетки находятся на доске.
            if (stroka1 < 0 || stroka1 >= BoardSize || stolbec1 < 0 || stolbec1 >= BoardSize
                || stroka2 < 0 || stroka2 >= BoardSize || stolbec2 < 0 || stolbec2 >= BoardSize)
            {
                hodKorrektny = false;
                prichina = "координаты вне доски";
            }

            if (hodKorrektny)
            {
                char figura = doska[stroka1, stolbec1];
                char kletkaNaznacheniya = doska[stroka2, stolbec2];

                // Проверяем, есть ли своя фигура на исходной клетке.
                if (!EtoFigura(figura))
                {
                    hodKorrektny = false;
                    prichina = "на исходной клетке нет фигуры";
                }
                else if (!SvoyaFigura(figura, belyyHod))
                {
                    hodKorrektny = false;
                    prichina = "это не ваша фигура";
                }
                else if (stroka1 == stroka2 && stolbec1 == stolbec2)
                {
                    hodKorrektny = false;
                    prichina = "фигура должна пойти на другую клетку";
                }
                else if (SvoyaFigura(kletkaNaznacheniya, belyyHod))
                {
                    hodKorrektny = false;
                    prichina = "нельзя бить свою фигуру";
                }
                else if (kletkaNaznacheniya == 'K' || kletkaNaznacheniya == 'k')
                {
                    hodKorrektny = false;
                    prichina = "короля бить нельзя";
                }
                else if (!HodPoPravilam(doska, stroka1, stolbec1, stroka2, stolbec2))
                {
                    hodKorrektny = false;
                    prichina = "так " + NazvanieFigury(figura) + " не ходит или путь перекрыт";
                }
                else if (!HodBezShaha(doska, stroka1, stolbec1, stroka2, stolbec2))
                {
                    hodKorrektny = false;
                    prichina = "нельзя оставить своего короля под боем";
                }
            }

            // Пустая причина означает, что ход разрешён.
            return prichina;
        }

        static void SdelatHod(char[,] doska, int stroka1, int stolbec1, int stroka2, int stolbec2)
        {
            char figura = doska[stroka1, stolbec1];
            doska[stroka2, stolbec2] = figura;
            doska[stroka1, stolbec1] = '.';

            if (figura == 'P' && stroka2 == 0)
                doska[stroka2, stolbec2] = 'R';
            else if (figura == 'p' && stroka2 == BoardSize - 1)
                doska[stroka2, stolbec2] = 'r';
        }

        static bool EstLiHod(char[,] doska, bool belyyHod) // Проверяет, есть ли у текущей стороны хотя бы один легальный ход.
        {
            bool hodNayden = false; // Пока легальный ход не найден.
            for (int stroka1 = 0; stroka1 < BoardSize && !hodNayden; stroka1++) // Перебирает строки исходной клетки, пока ход не найден.
            {
                for (int stolbec1 = 0; stolbec1 < BoardSize && !hodNayden; stolbec1++) // Перебирает столбцы исходной клетки.
                {
                    if (SvoyaFigura(doska[stroka1, stolbec1], belyyHod)) // Проверяет, принадлежит ли фигура на клетке текущей стороне.
                    {
                        for (int stroka2 = 0; stroka2 < BoardSize && !hodNayden; stroka2++) // Перебирает строки клетки назначения.
                        {
                            for (int stolbec2 = 0; stolbec2 < BoardSize && !hodNayden; stolbec2++) // Перебирает столбцы клетки назначения.
                            {
                                // Проверяет, разрешён ли ход с исходной клетки на клетку назначения.
                                if (ProveritHod(doska, stroka1, stolbec1, stroka2, stolbec2, belyyHod).Length == 0)
                                    hodNayden = true; // Пустая причина означает, что ход легален.
                            }
                        }
                    }
                }
            }

            return hodNayden; // Возвращает true, если ход найден, иначе false.
        }

        static int ProveritOkonchanieIgry(char[,] doska, bool belyyHod)
        {
            if (EstLiHod(doska, belyyHod))
                return 0;
            if (KorolPodBoem(doska, belyyHod))
                return 1; // мат
            return 2; // пат
        }

        static void IgraVShahmaty()
        {
            if (OperatingSystem.IsWindows())
                Console.OutputEncoding = Encoding.UTF8;

            char[,] doska = SozdatDosku();
            bool belyyHod = true;
            int nomerHoda = 1;
            bool igraIdet = true;

            while (igraIdet)
            {
                Console.Clear();
                VyvestiDosku(doska);

                int sostoyanie = ProveritOkonchanieIgry(doska, belyyHod);
                if (sostoyanie == 1)
                {
                    Console.WriteLine();
                    Console.WriteLine("МАТ! Победили " + (belyyHod ? "чёрные" : "белые") + ".");
                    Console.WriteLine("Нажмите любую клавишу...");
                    Console.ReadKey();
                    igraIdet = false;
                }
                else if (sostoyanie == 2)
                {
                    Console.WriteLine();
                    Console.WriteLine("ПАТ! Ничья: у " + (belyyHod ? "белых" : "чёрных") + " нет ни одного хода.");
                    Console.WriteLine("Нажмите любую клавишу...");
                    Console.ReadKey();
                    igraIdet = false;
                }
                else
                {
                    if (KorolPodBoem(doska, belyyHod))
                        Console.WriteLine("ШАХ! Король под боем — нужно уйти из-под удара.");

                    Console.WriteLine();
                    Console.WriteLine("Ход " + nomerHoda + (belyyHod ? "." : "...") + " Играют " + (belyyHod ? "белые" : "чёрные") + ". Формат хода: e2 e4");
                    Console.WriteLine("Белые: ♔♖♘♙   Чёрные: ♚♜♞♟");

                    bool hodSdelan = false;
                    while (igraIdet && !hodSdelan)
                    {
                        string[]? kletkiHoda = VvestiHod("Ваш ход ('выход' — в меню): ");
                        if (kletkiHoda == null)
                            igraIdet = false;
                        else
                        {
                            int stroka1 = RazobratStroku(kletkiHoda[0]);
                            int stolbec1 = RazobratStolbec(kletkiHoda[0]);
                            int stroka2 = RazobratStroku(kletkiHoda[1]);
                            int stolbec2 = RazobratStolbec(kletkiHoda[1]);

                            string prichina = ProveritHod(doska, stroka1, stolbec1, stroka2, stolbec2, belyyHod);
                            if (!string.IsNullOrEmpty(prichina))
                            {
                                ProigratMp3(ErrorSound);
                                Console.WriteLine("ход невозможен: " + prichina);
                            }
                            else
                            {
                                SdelatHod(doska, stroka1, stolbec1, stroka2, stolbec2);
                                belyyHod = !belyyHod;
                                if (belyyHod)
                                    nomerHoda++;
                                hodSdelan = true;
                            }
                        }
                    }
                }
            }
        }

        static bool PodtverditVyhod()
        {
            Console.WriteLine("Вы хотите выйти из программы? Для подтверждения нажмите <д> или остаться <н>");

            bool otvetPoluchen = false;
            bool vyhodPodtverzhden = false;

            while (!otvetPoluchen)
            {
                string? otvet = Console.ReadLine();
                if (otvet != null)
                {
                    if (otvet == "д")
                    {
                        vyhodPodtverzhden = true;
                        otvetPoluchen = true;
                    }
                    else if (otvet == "н")
                        otvetPoluchen = true;
                    else
                    {
                        ProigratMp3(ErrorSound);
                        Console.WriteLine("вы ввели что-то не то");
                        Console.WriteLine("попробуйте еще раз");
                    }
                }
            }

            return vyhodPodtverzhden;
        }

        public static void Main(string[] args)
        {
            bool vyhod = false;

            while (!vyhod)
            {
                string[] punkty = { "1.Отгадай ответ", "2.Об авторе", "3.Сортировка массива", "4.Игра", "5.Выход" };
                int nomerPunkta = PokazatMenu(punkty);

                if (nomerPunkta == 0)
                    OtgadayOtvet();
                else if (nomerPunkta == 1)
                    PokazatAvtora();
                else if (nomerPunkta == 2)
                    SortirovkaMassiva();
                else if (nomerPunkta == 3)
                    IgraVShahmaty();
                else
                    vyhod = PodtverditVyhod();
            }
        }
    }
}
