using System.Data;
using System.Media;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;

namespace _2doloohonog
{
    /// <summary>
    /// Цэцэрлэгийн насны хүүхдэд зориулсан "Тоо сурах" тоглоом.
    /// Мэдээллийн сангийн код бүр энэ файл дотор байна.
    /// </summary>
    public partial class Form1 : Form
    {
        // ---------- Мэдээллийн сан ----------
        private const string ConnectionString =
            @"Server=(localdb)\MSSQLLocalDB;Database=kindergarden;Integrated Security=true;Encrypt=false;";

        private const string MasterConnectionString =
            @"Server=(localdb)\MSSQLLocalDB;Database=master;Integrated Security=true;Encrypt=false;";

        // ---------- Өнгө ----------
        // Color нь compile-time тогтмол биш (struct) тул const болгож болохгүй.
        // static readonly нь зөвхөн нэг удаа үүсч, дараа нь өөрчлөгдөхгүй байхыг батална.
        // Хүсвэл Color.FromArgb(...) гэж шууд бичиж болно, гэхдээ код дотор давтагдана.
        private static readonly Color Primary = Color.FromArgb(67, 160, 71);
        private static readonly Color PrimaryDark = Color.FromArgb(31, 111, 99);
        private static readonly Color TextDark = Color.FromArgb(55, 71, 79);
        private static readonly Color TextDim = Color.FromArgb(117, 117, 117);
        private static readonly Color Orange = Color.FromArgb(251, 140, 0);
        private static readonly Color Danger = Color.FromArgb(229, 57, 53);
        private static readonly Color MatchLeft = Color.FromArgb(30, 136, 229);
        private static readonly Color MatchLeftSelected = Color.FromArgb(13, 71, 161);
        private static readonly Color MatchRight = Color.FromArgb(142, 36, 170);
        private static readonly Color MatchWrong = Color.FromArgb(229, 57, 53);
        private static readonly Color MatchDone = Color.FromArgb(67, 160, 71);

        private static readonly string[] CountEmojis =
        {
            "🍎", "⭐", "🐤", "🌸", "🎈", "🚗", "🐟", "🍌"
        };

        private enum QuizKind { AddSub, Count }

        private const int QuizTotal = 10;

        private readonly Random _rnd = new();
        private readonly Dictionary<int, string> _numberWords = new();
        private readonly Dictionary<int, Button> _numberButtons = new();
        private Panel[] _panels = Array.Empty<Panel>();

        private QuizKind _quizKind;
        private int _quizIndex;
        private int _quizScore;
        private int _answer;
        private bool _answered;
        private int[] _quizOptions = Array.Empty<int>();

        private Button? _matchLeftButton;
        private Button? _matchWrongButton;
        private int _matchLeftValue;
        private int _matchedPairs;
        private bool _matchBusy;
        private Action? _restartAction;

        private string PlayerName
        {
            get
            {
                string name = txtPlayerName.Text;
                return string.IsNullOrWhiteSpace(name) ? "Бяцхан найз" : name;
            }
        }

        public Form1()
        {
            InitializeComponent();

            _numberButtons[1] = btnNum1;
            _numberButtons[2] = btnNum2;
            _numberButtons[3] = btnNum3;
            _numberButtons[4] = btnNum4;
            _numberButtons[5] = btnNum5;
            _numberButtons[6] = btnNum6;
            _numberButtons[7] = btnNum7;
            _numberButtons[8] = btnNum8;
            _numberButtons[9] = btnNum9;
            _numberButtons[10] = btnNum10;
            _numberButtons[11] = btnNum11;
            _numberButtons[12] = btnNum12;
            _numberButtons[13] = btnNum13;
            _numberButtons[14] = btnNum14;
            _numberButtons[15] = btnNum15;
            _numberButtons[16] = btnNum16;
            _numberButtons[17] = btnNum17;
            _numberButtons[18] = btnNum18;
            _numberButtons[19] = btnNum19;
            _numberButtons[20] = btnNum20;

            _panels = new[] { pnlHome, pnlNumbers, pnlQuiz, pnlMatch, pnlResult };

            WindowState = FormWindowState.Maximized;
        }

        // =====================================================================
        //  МЭДЭЭЛЛИЙН САН
        // =====================================================================

        private static SqlConnection Open()
        {
            SqlConnection holbolt = new SqlConnection(ConnectionString);
            holbolt.Open();
            return holbolt;
        }

        private static void EnsureDatabase()
        {
            using (SqlConnection holbolt = new SqlConnection(MasterConnectionString))
            {
                holbolt.Open();

                using (SqlCommand komand = new SqlCommand(
                    "IF DB_ID(N'kindergarden') IS NULL CREATE DATABASE [kindergarden];", holbolt))
                {
                    komand.ExecuteNonQuery();
                }
            }
        }

        private static void EnsureSchema()
        {
            string zam = Path.Combine(AppContext.BaseDirectory, "database.sql");

            if (!File.Exists(zam))
            {
                throw new FileNotFoundException("database.sql файл олдсонгүй.", zam);
            }

            string skript = File.ReadAllText(zam);
            string[] bagtsuud = Regex.Split(
                skript,
                @"^\s*GO\s*$",
                RegexOptions.Multiline | RegexOptions.IgnoreCase);

            using (SqlConnection holbolt = Open())
            {
                foreach (string bagts in bagtsuud)
                {
                    if (string.IsNullOrWhiteSpace(bagts)) continue;

                    using (SqlCommand komand = new SqlCommand(bagts, holbolt) { CommandTimeout = 120 })
                    {
                        komand.ExecuteNonQuery();
                    }
                }
            }
        }

        private static DataTable Query(string asuult, params SqlParameter[] parametruud)
        {
            using (SqlConnection holbolt = Open())
            using (SqlCommand komand = new SqlCommand(asuult, holbolt))
            {
                if (parametruud.Length > 0)
                {
                    komand.Parameters.AddRange(parametruud);
                }

                using (SqlDataAdapter adapter = new SqlDataAdapter(komand))
                {
                    DataTable husnegt = new DataTable();
                    adapter.Fill(husnegt);
                    return husnegt;
                }
            }
        }

        private static int Execute(string asuult, params SqlParameter[] parametruud)
        {
            using (SqlConnection holbolt = Open())
            using (SqlCommand komand = new SqlCommand(asuult, holbolt))
            {
                if (parametruud.Length > 0)
                {
                    komand.Parameters.AddRange(parametruud);
                }

                return komand.ExecuteNonQuery();
            }
        }

        // =====================================================================
        //  АЧААЛАХ
        // =====================================================================

        private void Form1_Load(object? ilgeegch, EventArgs uilYavdal)
        {
            try
            {
                EnsureDatabase();
                EnsureSchema();

                LoadNumberWords();
                ShowHome();
                ApplyStartupScreen();
            }
            catch (Exception aldaa)
            {
                ShowDatabaseError(aldaa);
            }
        }

        private void ApplyStartupScreen()
        {
            switch (Environment.GetEnvironmentVariable("TOO_SURAH_SCREEN"))
            {
                case "numbers": ShowNumbers(); break;
                case "add": StartQuiz(QuizKind.AddSub); break;
                case "count": StartQuiz(QuizKind.Count); break;
                case "match": ShowMatching(); break;
            }
        }

        private void ShowDatabaseError(Exception aldaa)
        {
            MessageBox.Show(
                "Мэдээллийн сантай холбогдоход алдаа гарлаа.\n\n" +
                "1. SQL Server LocalDB суусан эсэхээ шалгана уу.\n" +
                "2. kindergarden database байгаа эсэхээ шалгана уу.\n\n" +
                "Дэлгэрэнгүй: " + aldaa.Message,
                "Холбогдож чадсангүй",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);

            lblWelcome.Text = "Мэдээллийн сантай холбогдож чадсангүй 😢";
            lblWelcomeSub.Text = aldaa.Message;
        }

        private void LoadNumberWords()
        {
            _numberWords.Clear();

            DataTable husnegt = Query("SELECT Number, Word FROM dbo.Numbers ORDER BY Number");

            foreach (DataRow mor in husnegt.Rows)
            {
                int too = Convert.ToInt32(mor["Number"]);
                _numberWords[too] = mor["Word"].ToString() ?? too.ToString();
            }
        }

        // =====================================================================
        //  ДЭЛГЭЦ СОЛИХ
        // =====================================================================

        private void ShowScreen(Panel delgets)
        {
            timerNext.Stop();
            timerMatch.Stop();

            foreach (Panel panel in _panels)
            {
                panel.Visible = ReferenceEquals(panel, delgets);
            }

            btnBack.Visible = !ReferenceEquals(delgets, pnlHome);
        }

        // =====================================================================
        //  НҮҮР ХУУДАС
        // =====================================================================

        private void ShowHome()
        {
            ShowScreen(pnlHome);
            UpdatePlayerLabel();
            LoadResults();
        }

        private void UpdatePlayerLabel()
        {
            lblPlayer.Text = "Тоглогч: " + PlayerName;
        }

        private void LoadResults()
        {
            lstResults.BeginUpdate();
            lstResults.Items.Clear();

            try
            {
                AddResults();
            }
            catch (Exception aldaa)
            {
                lstResults.Items.Add("Оноо уншихад алдаа гарлаа: " + aldaa.Message);
            }

            lstResults.EndUpdate();
        }

        private void AddResults()
        {
            DataTable husnegt = Query(
                @"SELECT TOP 6 PlayerName, Activity, Score, Total, PlayedAt
                  FROM dbo.GameResults
                  ORDER BY ResultID DESC");

            if (husnegt.Rows.Count == 0)
            {
                lstResults.Items.Add("Одоогоор бүртгэгдсэн оноо байхгүй. Эхний тоглоомоо эхлүүлээрэй! 🌟");
                return;
            }

            foreach (DataRow mor in husnegt.Rows)
            {
                lstResults.Items.Add(FormatResult(mor));
            }
        }

        private static string FormatResult(DataRow mor)
        {
            return $"   {mor["Score"]}/{mor["Total"]}   ·   {mor["Activity"]}   ·   " +
                   $"{mor["PlayerName"]}   ·   {((DateTime)mor["PlayedAt"]):yyyy.MM.dd}";
        }

        // =====================================================================
        //  ТОО СУРАХ
        // =====================================================================

        private void ShowNumbers()
        {
            ShowScreen(pnlNumbers);
            ShowNumber(1);
        }

        private void ShowNumber(int too)
        {
            lblBigNumber.Text = too.ToString();
            lblNumberWord.Text = GetNumberWord(too);
            lblStars.Text = string.Join("   ", Enumerable.Repeat("⭐", too));

            HighlightNumberButton(too);
        }

        private string GetNumberWord(int too)
        {
            return _numberWords.TryGetValue(too, out string? ug) ? ug : too.ToString();
        }

        private void HighlightNumberButton(int songoson)
        {
            foreach (KeyValuePair<int, Button> hos in _numberButtons)
            {
                hos.Value.FlatAppearance.BorderSize = hos.Key == songoson ? 4 : 0;
            }
        }

        // =====================================================================
        //  АСУУЛТЫН ТОГЛООМ (Нэмэх·Хасах, Дүрс тоолох)
        // =====================================================================

        private void StartQuiz(QuizKind turul)
        {
            _quizKind = turul;
            _quizIndex = 0;
            _quizScore = 0;
            _answered = false;

            lblQuizTitle.Text = turul == QuizKind.Count
                ? "🍎  Дүрс тоолох"
                : "➕  Нэмэх · Хасах";

            ShowScreen(pnlQuiz);
            NextQuestion();
        }

        private void NextQuestion()
        {
            timerNext.Stop();

            if (_quizIndex >= QuizTotal)
            {
                string uilAjillagaa = _quizKind == QuizKind.Count
                    ? "Дүрс тоолох"
                    : "Нэмэх · Хасах";

                ShowGameResult(uilAjillagaa, _quizScore, QuizTotal, () => StartQuiz(_quizKind));
                return;
            }

            _answered = false;
            GenerateQuestion();
            UpdateQuizHeader();

            ResetAnswerButtons();
            RenderAnswers();
        }

        private void UpdateQuizHeader()
        {
            lblQuizProgress.Text = $"Асуулт {_quizIndex + 1} / {QuizTotal}";
            lblQuizScore.Text = $"⭐ Оноо: {_quizScore}";
            lblQuizFeedback.Text = "";
            btnQuizNext.Visible = false;
        }

        private void GenerateQuestion()
        {
            if (_quizKind == QuizKind.AddSub)
            {
                GenerateAddSubQuestion();
            }
            else
            {
                GenerateCountQuestion();
            }
        }

        private void GenerateAddSubQuestion()
        {
            bool nemeh = _rnd.Next(2) == 0;
            int a;
            int b;

            if (nemeh)
            {
                a = _rnd.Next(1, 15);
                b = _rnd.Next(1, 21 - a);
                _answer = a + b;
                lblQuizQuestion.Text = $"{a}  +  {b}  =  ?";
            }
            else
            {
                a = _rnd.Next(2, 21);
                b = _rnd.Next(1, a);
                _answer = a - b;
                lblQuizQuestion.Text = $"{a}  −  {b}  =  ?";
            }

            lblQuizHint.Text = "Зөв хариултыг сонгоорой";
            lblQuizQuestion.Font = new Font("Segoe UI Semibold", 50F);
            _quizOptions = BuildOptions(_answer, 20);
        }

        private void GenerateCountQuestion()
        {
            int too = _rnd.Next(1, 11);
            string durs = CountEmojis[_rnd.Next(CountEmojis.Length)];
            _answer = too;

            StringBuilder text = new StringBuilder();
            for (int i = 0; i < too; i++)
            {
                if (i > 0) text.Append("  ");
                text.Append(durs);
            }

            lblQuizQuestion.Text = text.ToString();
            lblQuizHint.Text = "Хэдэн дүрс байна вэ?";
            lblQuizQuestion.Font = new Font("Segoe UI Emoji", 44F);
            _quizOptions = BuildOptions(_answer, 12);
        }

        private int[] BuildOptions(int hariult, int deed)
        {
            HashSet<int> utguud = new HashSet<int> { hariult };
            int hamgaalalt = 0;

            while (utguud.Count < 4 && hamgaalalt++ < 200)
            {
                int zuruu = _rnd.Next(1, 4);
                int songolt = hariult + (_rnd.Next(2) == 0 ? zuruu : -zuruu);

                if (songolt >= 0 && songolt <= deed)
                {
                    utguud.Add(songolt);
                }
            }

            while (utguud.Count < 4)
            {
                utguud.Add(_rnd.Next(0, deed + 1));
            }

            return utguud.OrderBy(_ => _rnd.Next()).ToArray();
        }

        private void ResetAnswerButtons()
        {
            foreach (Button tovch in new[] { btnAnswer1, btnAnswer2, btnAnswer3, btnAnswer4 })
            {
                tovch.BackColor = Color.White;
                tovch.ForeColor = TextDark;
                tovch.FlatAppearance.BorderColor = Color.FromArgb(255, 204, 128);
                tovch.FlatAppearance.BorderSize = 2;
            }
        }

        private void RenderAnswers()
        {
            Button[] tovchnuud = { btnAnswer1, btnAnswer2, btnAnswer3, btnAnswer4 };

            for (int i = 0; i < tovchnuud.Length && i < _quizOptions.Length; i++)
            {
                tovchnuud[i].Text = _quizOptions[i].ToString();
                tovchnuud[i].Tag = _quizOptions[i];
            }
        }

        private void btnAnswer_Click(object? ilgeegch, EventArgs uilYavdal)
        {
            if (_answered) return;
            if (ilgeegch is not Button tovch || tovch.Tag is not int utga) return;

            if (utga == _answer)
            {
                HandleCorrectAnswer(tovch);
            }
            else
            {
                HandleWrongAnswer(tovch);
            }
        }

        private void HandleCorrectAnswer(Button tovch)
        {
            _answered = true;
            _quizScore++;

            lblQuizScore.Text = $"⭐ Оноо: {_quizScore}";
            tovch.BackColor = Primary;
            tovch.ForeColor = Color.White;
            lblQuizFeedback.Text = "🎉 Зөв! Гайхалтай!";
            lblQuizFeedback.ForeColor = Primary;
            btnQuizNext.Visible = true;
            SystemSounds.Asterisk.Play();

            _quizIndex++;
            timerNext.Start();
        }

        private void HandleWrongAnswer(Button tovch)
        {
            tovch.BackColor = Danger;
            tovch.ForeColor = Color.White;
            lblQuizFeedback.Text = "Буруу байна, дахин оролдоорой 🙂";
            lblQuizFeedback.ForeColor = Danger;
            SystemSounds.Hand.Play();
        }

        private void btnQuizNext_Click(object? ilgeegch, EventArgs uilYavdal)
        {
            NextQuestion();
        }

        private void timerNext_Tick(object? ilgeegch, EventArgs uilYavdal)
        {
            timerNext.Stop();
            NextQuestion();
        }

        // =====================================================================
        //  ТООГ ЗУРАГТАЙ ХОЛБОХ
        // =====================================================================

        private void ShowMatching()
        {
            ResetMatchState();
            ShowScreen(pnlMatch);
            ResetMatchLabels();
            SetupMatchBoard();
        }

        private void ResetMatchState()
        {
            _matchLeftButton = null;
            _matchWrongButton = null;
            _matchLeftValue = 0;
            _matchedPairs = 0;
            _matchBusy = false;
        }

        private void ResetMatchLabels()
        {
            lblMatchFeedback.ForeColor = Primary;
            lblMatchFeedback.Text = "Эхлээд тоог сонгоорой 🙂";
            lblMatchInfo.Text = "Хос: 0 / 6";
        }

        private void SetupMatchBoard()
        {
            Button[] zuunTovchnuud = { btnLeft1, btnLeft2, btnLeft3, btnLeft4, btnLeft5, btnLeft6 };
            Button[] baruunTovchnuud = { btnRight1, btnRight2, btnRight3, btnRight4, btnRight5, btnRight6 };

            List<int> toonuud = Enumerable.Range(1, 8)
                .OrderBy(_ => _rnd.Next())
                .Take(6)
                .ToList();

            int[] zuunDaraalal = toonuud.OrderBy(_ => _rnd.Next()).ToArray();
            int[] baruunDaraalal = toonuud.OrderBy(_ => _rnd.Next()).ToArray();

            for (int i = 0; i < 6; i++)
            {
                PrepareMatchButton(zuunTovchnuud[i], zuunDaraalal[i].ToString(), zuunDaraalal[i], MatchLeft);
                PrepareMatchButton(baruunTovchnuud[i], DotText(baruunDaraalal[i]), baruunDaraalal[i], MatchRight);
            }
        }

        private static void PrepareMatchButton(Button tovch, string text, int utga, Color ungu)
        {
            tovch.Text = text;
            tovch.Tag = utga;
            tovch.BackColor = ungu;
        }

        private static string DotText(int too)
        {
            StringBuilder text = new StringBuilder();

            for (int i = 0; i < too; i++)
            {
                if (i > 0 && i % 5 == 0) text.Append('\n');
                text.Append('●');
            }

            return text.ToString();
        }

        private void btnLeftCard_Click(object? ilgeegch, EventArgs uilYavdal)
        {
            if (_matchBusy) return;
            if (ilgeegch is not Button tovch) return;
            if (tovch.Tag as string == "matched") return;

            SelectLeftCard(tovch);
        }

        private void SelectLeftCard(Button tovch)
        {
            if (_matchLeftButton != null && _matchLeftButton != tovch)
            {
                _matchLeftButton.BackColor = MatchLeft;
            }

            _matchLeftButton = tovch;
            _matchLeftValue = tovch.Tag is int utga ? utga : 0;
            tovch.BackColor = MatchLeftSelected;
            lblMatchFeedback.ForeColor = PrimaryDark;
            lblMatchFeedback.Text = $"Сонгосон тоо: {_matchLeftValue}. Одоо зөв дүрсийг товш.";
        }

        private void btnRightCard_Click(object? ilgeegch, EventArgs uilYavdal)
        {
            if (_matchBusy) return;
            if (ilgeegch is not Button tovch) return;
            if (tovch.Tag as string == "matched") return;

            if (_matchLeftButton is null || _matchLeftValue == 0)
            {
                ShowMatchWarning();
                return;
            }

            _matchBusy = true;
            int baruunUtga = tovch.Tag is int utga ? utga : -1;

            if (_matchLeftValue == baruunUtga)
            {
                CompleteMatch(tovch);
            }
            else
            {
                HandleWrongMatch(tovch);
            }
        }

        private void ShowMatchWarning()
        {
            lblMatchFeedback.ForeColor = Danger;
            lblMatchFeedback.Text = "Эхлээд зүүн талын тоог сонгоорой 🙂";
        }

        private void CompleteMatch(Button baruunTovch)
        {
            _matchLeftButton!.Tag = "matched";
            _matchLeftButton.BackColor = MatchDone;

            baruunTovch.Tag = "matched";
            baruunTovch.BackColor = MatchDone;

            _matchedPairs++;
            lblMatchInfo.Text = $"Хос: {_matchedPairs} / 6";
            lblMatchFeedback.ForeColor = Primary;
            lblMatchFeedback.Text = "🎉 Зөв холболоо!";
            SystemSounds.Asterisk.Play();

            _matchLeftButton = null;
            _matchLeftValue = 0;
            _matchBusy = false;

            if (_matchedPairs == 6)
            {
                ShowGameResult("Тоог холбох", 6, 6, ShowMatching);
            }
        }

        private void HandleWrongMatch(Button baruunTovch)
        {
            _matchWrongButton = baruunTovch;
            baruunTovch.BackColor = MatchWrong;
            lblMatchFeedback.ForeColor = Danger;
            lblMatchFeedback.Text = "Буруу байна, дахин оролдоорой 🙂";
            SystemSounds.Hand.Play();
            timerMatch.Start();
        }

        private void ResetWrongMatch()
        {
            timerMatch.Stop();

            if (_matchWrongButton != null)
            {
                _matchWrongButton.BackColor = MatchRight;
                _matchWrongButton = null;
            }

            if (_matchLeftButton != null)
            {
                _matchLeftButton.BackColor = MatchLeft;
                _matchLeftButton = null;
            }

            _matchLeftValue = 0;
            _matchBusy = false;
        }

        private void timerMatch_Tick(object? ilgeegch, EventArgs uilYavdal)
        {
            ResetWrongMatch();
        }

        // =====================================================================
        //  ТОГЛООМЫН ДҮН
        // =====================================================================

        private void ShowGameResult(string uilAjillagaa, int onoo, int niit, Action dahinEhleh)
        {
            bool hadgalsan = SaveResult(uilAjillagaa, onoo, niit);
            _restartAction = dahinEhleh;

            ShowScreen(pnlResult);

            lblResultEmoji.Text = GetResultEmoji(onoo, niit);
            lblResultTitle.Text = GetResultTitle(onoo, niit);
            lblResultScore.Text = $"{onoo} / {niit}";
            lblResultActivity.Text = uilAjillagaa;
            lblResultSaved.Text = hadgalsan
                ? "Оноо мэдээллийн санд хадгалагдлаа ✅"
                : "Оноог хадгалж чадсангүй ⚠️";
            lblResultSaved.ForeColor = hadgalsan ? Primary : Danger;
            lblResultStars.Text = onoo > 0 ? new string('⭐', onoo) : "🌱";
        }

        private static string GetResultEmoji(int onoo, int niit)
        {
            if (onoo == niit) return "🏆";
            return onoo * 10 >= niit * 6 ? "🎉" : "💪";
        }

        private static string GetResultTitle(int onoo, int niit)
        {
            if (onoo == niit) return "Гайхалтай!";
            return onoo * 10 >= niit * 6 ? "Сайн байна!" : "Дахин оролдоорой!";
        }

        private bool SaveResult(string uilAjillagaa, int onoo, int niit)
        {
            try
            {
                string ner = PlayerName;
                if (ner.Length > 60) ner = ner[..60];

                Execute(
                    @"INSERT INTO dbo.GameResults (PlayerName, Activity, Score, Total)
                      VALUES (@player, @activity, @score, @total)",
                    new SqlParameter("@player", ner),
                    new SqlParameter("@activity", uilAjillagaa),
                    new SqlParameter("@score", onoo),
                    new SqlParameter("@total", niit));

                return true;
            }
            catch
            {
                return false;
            }
        }

        // =====================================================================
        //  ТОВЧНЫ ҮЙЛДЛҮҮД
        // =====================================================================

        private void btnBack_Click(object? ilgeegch, EventArgs uilYavdal)
        {
            ShowHome();
        }

        private void btnNumbers_Click(object? ilgeegch, EventArgs uilYavdal)
        {
            ShowNumbers();
        }

        private void btnAddSub_Click(object? ilgeegch, EventArgs uilYavdal)
        {
            StartQuiz(QuizKind.AddSub);
        }

        private void btnCount_Click(object? ilgeegch, EventArgs uilYavdal)
        {
            StartQuiz(QuizKind.Count);
        }

        private void btnMatch_Click(object? ilgeegch, EventArgs uilYavdal)
        {
            ShowMatching();
        }

        private void btnNum_Click(object? ilgeegch, EventArgs uilYavdal)
        {
            if (ilgeegch is Button tovch && int.TryParse(tovch.Text, out int too))
            {
                ShowNumber(too);
            }
        }

        private void txtPlayerName_TextChanged(object? ilgeegch, EventArgs uilYavdal)
        {
            UpdatePlayerLabel();
        }

        private void btnPlayAgain_Click(object? ilgeegch, EventArgs uilYavdal)
        {
            _restartAction?.Invoke();
        }

        private void btnHomeFromResult_Click(object? ilgeegch, EventArgs uilYavdal)
        {
            ShowHome();
        }
    }
}
