using System.Collections.Generic;
using Rescuer.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Rescuer.Game
{
    /// <summary>The operator's remote desk: sign in, then pick a call or buy a place on the city itself.</summary>
    [RequireComponent(typeof(UIDocument))]
    public class CentralScreen : MonoBehaviour
    {
        [SerializeField] StyleSheet style;
        [SerializeField] CityView city;
        [SerializeField] Camera view;

        readonly Dictionary<string, Button> labels = new Dictionary<string, Button>();
        VisualElement root, details;
        string selected;

        public string Selected => selected;

        void Start()
        {
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            root = GetComponent<UIDocument>().rootVisualElement;
            root.styleSheets.Add(style);
            root.AddToClassList("root");
            // Narrow road-sign lettering where the system has it; the default font otherwise.
            var font = Font.CreateDynamicFontFromOSFont(new[] { "Bahnschrift", "DIN Alternate", "Arial" }, 32);
            if (font != null) root.style.unityFontDefinition = FontDefinition.FromFont(font);

            if (CareerSession.Career != null) ShowMap();
            else ShowSignIn();
        }

        // ---- Sign in ----

        void ShowSignIn()
        {
            root.Clear();
            city.Show(null);
            var save = SaveStore.Load();
            var box = Add(root, new VisualElement(), "signin");
            Add(box, new Label("Central de resgate"), "headline");

            if (save != null)
            {
                Add(box, new Button(() => Enter(new Career(save))) { text = "Entrar como " + save.operatorName, name = "enter" }, "action");
                var replace = Add(box, new Button { text = "Trocar de operador" }, "quiet");
                replace.clicked += () =>
                {
                    box.Clear();
                    Add(box, new Label("Trocar de operador"), "headline");
                    Add(box, new Label($"O save de {save.operatorName} será apagado: {Money.Format(save.balance)} e {save.owned.Count} base(s)."), "text");
                    AddNameForm(box, "Apagar e começar");
                    Add(box, new Button(ShowSignIn) { text = "Cancelar" }, "quiet");
                };
                return;
            }
            Add(box, new Label("O terremoto derrubou a luz da cidade. Você pilota os drones daqui."), "text");
            AddNameForm(box, "Abrir conta");
        }

        void AddNameForm(VisualElement box, string action)
        {
            var field = Add(box, new TextField("Nome do operador") { maxLength = Career.MaxNameLength, name = "name" }, "name");
            var button = Add(box, new Button(() => SignIn(field.value)) { text = action, name = "create" }, "action");
            button.SetEnabled(false);
            field.RegisterValueChangedCallback(e => button.SetEnabled(Career.CleanName(e.newValue) != ""));
            field.RegisterCallback<KeyDownEvent>(e =>
            {
                if (e.keyCode == KeyCode.Return || e.keyCode == KeyCode.KeypadEnter) SignIn(field.value);
            }, TrickleDown.TrickleDown);
            field.schedule.Execute(() => field.Focus());
        }

        /// <summary>Starts a new career, replacing the save.</summary>
        public void SignIn(string operatorName)
        {
            if (Career.CleanName(operatorName) == "") return;
            var career = Career.Create(operatorName, System.Environment.TickCount & 0xFFFF);
            SaveStore.Write(career.Save);
            Enter(career);
        }

        void Enter(Career career)
        {
            CareerSession.Career = career;
            ShowMap();
        }

        // ---- Map ----

        void ShowMap()
        {
            var career = CareerSession.Career;
            root.Clear();
            labels.Clear();
            details = null;
            city.Show(career);

            foreach (var place in City.Places)
            {
                bool owned = career.Owns(place.Id), calling = career.MissionAt(place.Id) != null;
                var label = Add(root, new Button { name = "place-" + place.Id }, "place");
                label.EnableInClassList("owned", owned);
                label.EnableInClassList("calling", calling);
                Add(label, new Label(place.Name), "place-name");
                Add(label, new Label(calling ? "Pedido de resgate" : owned ? "Base sem chamados" : Money.Format(place.Price)), "place-state");
                string id = place.Id;
                label.clicked += () => Select(id);
                labels.Add(id, label);
            }

            var account = Add(root, new VisualElement { pickingMode = PickingMode.Ignore }, "account");
            Add(account, new Label("Conta salário de " + career.Save.operatorName), "text");
            Add(account, new Label(Money.Format(career.Save.balance)) { name = "balance" }, "balance");
            foreach (var entry in career.Save.ledger)
            {
                var line = Add(account, new VisualElement(), "ledger");
                Add(line, new Label(entry.text), "ledger-text");
                Add(line, new Label(Money.Format(entry.amount)), "ledger-amount").EnableInClassList("debit", entry.amount < 0);
            }
            if (career.Save.ledger.Count == 0) Add(account, new Label("Atenda um chamado para receber o primeiro salário."), "text");

            selected = null;
            PlaceLabels();
        }

        public void Select(string id)
        {
            selected = selected == id ? null : id;
            details?.RemoveFromHierarchy();
            details = null;
            foreach (var pair in labels) pair.Value.EnableInClassList("selected", pair.Key == selected);
            if (selected == null) return;

            var career = CareerSession.Career;
            var place = City.Find(id);
            details = Add(root, new VisualElement(), "details");
            Add(details, new Label(place.Name), "details-name");
            Add(details, new Label(place.Risk == 1 ? "Risco baixo" : place.Risk == 2 ? "Risco médio: réplicas mais fortes" : "Risco alto: prazos curtos e réplicas seguidas"), "text");

            float bonus = career.BatteryBonus(id);
            Add(details, new Label(bonus > 0f ? $"Bases vizinhas: bateria dura {bonus * 100f:0}% mais" : "Sem base vizinha para reforçar a bateria"), "text");

            if (career.MissionAt(id) != null)
                Add(details, new Button(StartMission) { text = "Enviar drone", name = "start" }, "action");
            else if (career.Owns(id))
                Add(details, new Label("Nenhum chamado aqui neste plantão."), "text");
            else
            {
                Add(details, new Label("A base libera os chamados daqui e reforça as vizinhas."), "text");
                var buy = Add(details, new Button(BuySelected) { text = "Comprar por " + Money.Format(place.Price), name = "buy" }, "action");
                buy.SetEnabled(career.CanBuy(id));
                if (!career.CanBuy(id)) Add(details, new Label("Faltam " + Money.Format(place.Price - career.Save.balance)), "text");
            }
            details.RegisterCallback<GeometryChangedEvent>(_ => PlaceDetails());
        }

        public void BuySelected()
        {
            string id = selected;
            if (id == null || !CareerSession.Career.Buy(id)) return;
            SaveStore.Write(CareerSession.Career.Save);
            ShowMap();
            city.TurnOn(id);
            Select(id);
        }

        public void StartMission()
        {
            var mission = selected != null ? CareerSession.Career.MissionAt(selected) : null;
            if (mission == null) return;
            CareerSession.Mission = mission;
            SceneManager.LoadScene(CareerSession.MissionScene);
        }

        // ---- Keeping the text on the city ----

        void LateUpdate() => PlaceLabels();

        void PlaceLabels()
        {
            if (root.panel == null) return; // Not on screen yet.
            foreach (var pair in labels)
            {
                Vector2 at = PanelPosition(pair.Key);
                pair.Value.style.left = at.x;
                pair.Value.style.top = at.y;
            }
        }

        /// <summary>Beside its place, on whichever side has room.</summary>
        void PlaceDetails()
        {
            if (details == null || root.panel == null) return;
            Vector2 at = PanelPosition(selected);
            Rect screen = root.layout, box = details.layout;
            float left = at.x + 100f + box.width < screen.width ? at.x + 100f : at.x - 100f - box.width;
            details.style.left = Mathf.Clamp(left, 16f, Mathf.Max(16f, screen.width - box.width - 16f));
            details.style.top = Mathf.Clamp(at.y - box.height / 2f, 16f, Mathf.Max(16f, screen.height - box.height - 16f));
        }

        Vector2 PanelPosition(string id) =>
            RuntimePanelUtils.CameraTransformWorldToPanel(root.panel, CityView.LabelPosition(City.Find(id)), view);

        static T Add<T>(VisualElement parent, T child, string className) where T : VisualElement
        {
            child.AddToClassList(className);
            parent.Add(child);
            return child;
        }
    }
}
