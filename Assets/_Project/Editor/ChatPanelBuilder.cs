using System.IO;
using Chatan.Core;
using Chatan.Dev;
using Chatan.LLM;
using Chatan.Negotiation;
using Chatan.UI;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using H = Chatan.EditorTools.HudPrefabBuilder;

namespace Chatan.EditorTools
{
    /// <summary>
    /// Builds the chat window, its bubbles and the offer popup, and adds them to
    /// <c>Sandbox_Claudia</c>.
    /// </summary>
    /// <remarks>
    /// Menu <c>Chatan → UI</c>. "Build Chat Prefabs" overwrites the prefabs; "Set Up Chat
    /// Sandbox" can be run again without duplicating objects. Layout in pixels of the
    /// 1920×1080 reference screen: the window goes between the dice and "Terminar turno".
    /// </remarks>
    public static class ChatPanelBuilder
    {
        private const string PanelPath = H.PrefabFolder + "/ChatPanel.prefab";
        private const string PopupPath = H.PrefabFolder + "/TradeOfferPopup.prefab";
        private const string HumanBubblePath = H.PrefabFolder + "/ChatMessage_Human.prefab";
        private const string BotBubblePath = H.PrefabFolder + "/ChatMessage_Bot.prefab";
        private const string SystemBubblePath = H.PrefabFolder + "/ChatMessage_System.prefab";
        private const string IconFolder = "Assets/_Project/Art/UI/Icons";
        private const string TemplatesPath = "Assets/_Project/Data/Prompts/Templates/ReplyTemplates.asset";

        private const float WindowWidth = 640f;
        private const float WindowBottom = 186f;   // above "Terminar turno"
        private const float WindowTop = 322f;      // below "Tirar dados"
        private const float Margin = 14f;
        private const int MaxMessageLength = 200;

        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Vector2 TopCenter = new Vector2(0.5f, 1f);
        private static readonly Vector2 BottomCenter = new Vector2(0.5f, 0f);
        private static readonly Color WindowColor = new Color(0.13f, 0.13f, 0.17f, 0.97f);
        private static readonly Color FieldColor = new Color(0.95f, 0.95f, 0.95f, 1f);
        private static readonly Color NoticeColor = new Color(1f, 0.6f, 0.5f);
        private static readonly Color AcceptColor = new Color(0.45f, 0.8f, 0.45f);
        private static readonly Color RejectColor = new Color(0.9f, 0.5f, 0.45f);

        [MenuItem("Chatan/UI/Build Chat Prefabs")]
        public static void BuildPrefabs()
        {
            if (!H.TmpIsReady())
            {
                return;
            }

            H.RunInBuildScene(() =>
            {
                BuildBubble(HumanBubblePath, TextAnchor.UpperRight, 24f, FontStyles.Normal, false);
                BuildBubble(BotBubblePath, TextAnchor.UpperLeft, 24f, FontStyles.Normal, true);
                BuildBubble(SystemBubblePath, TextAnchor.UpperCenter, 20f, FontStyles.Italic, false);
                BuildPopup();
                BuildPanel();
            });
            Debug.Log($"[Chat] Prefabs saved in {H.PrefabFolder}.");
        }

        [MenuItem("Chatan/UI/Set Up Chat Sandbox")]
        public static void SetUpSandbox()
        {
            if (!File.Exists(H.SandboxScenePath))
            {
                Debug.LogError("[Chat] Run 'Set Up Build Sandbox' first.");
                return;
            }

            if (AssetDatabase.LoadAssetAtPath<GameObject>(PanelPath) == null)
            {
                BuildPrefabs();
            }

            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            var scene = EditorSceneManager.OpenScene(H.SandboxScenePath, OpenSceneMode.Single);
            var driver = Object.FindAnyObjectByType<BuildSandboxDriver>();
            var infoPanel = Object.FindAnyObjectByType<PlayerInfoPanel>();
            if (driver == null || infoPanel == null)
            {
                Debug.LogError("[Chat] Run 'Set Up Build Sandbox' first.");
                return;
            }

            var chat = Object.FindAnyObjectByType<ChatPanel>();
            if (chat == null)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(
                    AssetDatabase.LoadAssetAtPath<GameObject>(PanelPath), H.FindOrCreateCanvas().transform);
                chat = instance.GetComponent<ChatPanel>();

                // The discard and robber dialogs must cover the chat.
                var dialog = Object.FindAnyObjectByType<DiscardDialog>(FindObjectsInactive.Include);
                if (dialog != null)
                {
                    instance.transform.SetSiblingIndex(dialog.transform.GetSiblingIndex());
                }
            }

            var bootstrap = Object.FindAnyObjectByType<NegotiationBootstrap>();
            if (bootstrap == null)
            {
                bootstrap = new GameObject("Negotiation").AddComponent<NegotiationBootstrap>();
            }

            Wire(bootstrap,
                ("llmSettings", LlmPlaygroundBuilder.CreateSettings()),
                ("replyTemplates", AssetDatabase.LoadAssetAtPath<ReplyTemplates>(TemplatesPath)),
                ("chatPanel", chat),
                ("infoPanel", infoPanel));
            Wire(driver, ("negotiation", bootstrap));

            EditorSceneManager.SaveScene(scene, H.SandboxScenePath);
            Debug.Log($"[Chat] Chat sandbox ready in {H.SandboxScenePath}. Press Play, roll and click a bot card.");
        }

        // ---------------------------------------------------------------- bubbles

        private static void BuildBubble(string path, TextAnchor side, float fontSize, FontStyles style, bool withAuthor)
        {
            // The row takes the whole width; the bubble inside is as wide as its text.
            GameObject row = H.NewUi(Path.GetFileNameWithoutExtension(path), null);
            var rowLayout = row.AddComponent<HorizontalLayoutGroup>();
            SetUpLayout(rowLayout, side, 0f, new RectOffset());

            GameObject bubble = H.NewUi("Bubble", row.transform);
            var image = bubble.AddComponent<Image>();
            image.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
            image.type = Image.Type.Sliced;
            image.pixelsPerUnitMultiplier = 0.5f;
            image.raycastTarget = false;
            var bubbleLayout = bubble.AddComponent<VerticalLayoutGroup>();
            SetUpLayout(bubbleLayout, TextAnchor.UpperLeft, 0f, new RectOffset(16, 16, 8, 8));

            TMP_Text author = null;
            if (withAuthor)
            {
                author = H.NewText("Author", bubble.transform, "Bot", 18f, Color.white, FontStyles.Bold);
                author.alignment = TextAlignmentOptions.Left;
            }

            TMP_Text text = H.NewText("Text", bubble.transform, "Mensaje", fontSize, Color.white, style);
            text.alignment = TextAlignmentOptions.Left;
            text.textWrappingMode = TextWrappingModes.Normal;
            text.richText = false;
            var textLayout = text.gameObject.AddComponent<LayoutElement>();

            Wire(row.AddComponent<ChatMessageView>(),
                ("bubble", image), ("text", text), ("textLayout", textLayout), ("author", author));
            Save(row, path);
        }

        private static void SetUpLayout(HorizontalOrVerticalLayoutGroup group, TextAnchor alignment, float spacing, RectOffset padding)
        {
            group.childAlignment = alignment;
            group.spacing = spacing;
            group.padding = padding;
            group.childControlWidth = true;
            group.childControlHeight = true;
            group.childForceExpandWidth = false;
            group.childForceExpandHeight = false;
        }

        // ---------------------------------------------------------------- popup

        private static void BuildPopup()
        {
            GameObject root = H.NewUi("TradeOfferPopup", null);
            H.SetRect(root, Vector2.zero, new Vector2(1f, 0f), new Vector2(-16f, 44f), new Vector2(440f, 380f));
            root.AddComponent<Image>().color = WindowColor;

            TMP_Text title = H.NewText("Title", root.transform, "Contraoferta", 26f, Color.white, FontStyles.Bold);
            title.textWrappingMode = TextWrappingModes.Normal;
            H.SetRect(title.gameObject, TopCenter, TopCenter, new Vector2(0f, -10f), new Vector2(410f, 44f));

            ResourceBundleView youGive = BuildSide("YouGive", root.transform, "Tú das", -60f);
            ResourceBundleView youGet = BuildSide("YouGet", root.transform, "Tú recibes", -172f);

            TMP_Text cannotPay = H.NewText("CannotPay", root.transform, "No tienes suficientes recursos.", 20f, NoticeColor, FontStyles.Italic);
            H.SetRect(cannotPay.gameObject, BottomCenter, BottomCenter, new Vector2(0f, 74f), new Vector2(410f, 26f));

            Button accept = NewColorButton("AcceptButton", root.transform, "Aceptar", AcceptColor);
            H.SetRect(accept.gameObject, BottomCenter, BottomCenter, new Vector2(-103f, 14f), new Vector2(192f, 56f));
            Button reject = NewColorButton("RejectButton", root.transform, "Rechazar", RejectColor);
            H.SetRect(reject.gameObject, BottomCenter, BottomCenter, new Vector2(103f, 14f), new Vector2(192f, 56f));

            Wire(root.AddComponent<TradeOfferPopup>(),
                ("title", title), ("youGive", youGive), ("youGet", youGet),
                ("acceptButton", accept), ("rejectButton", reject), ("cannotPayNotice", cannotPay.gameObject));
            root.SetActive(false);
            Save(root, PopupPath);
        }

        private static ResourceBundleView BuildSide(string name, Transform parent, string label, float y)
        {
            GameObject side = H.NewUi(name, parent);
            H.SetRect(side, TopCenter, TopCenter, new Vector2(0f, y), new Vector2(410f, 104f));
            side.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.06f);

            TMP_Text text = H.NewText("Label", side.transform, label, 20f, Color.white, FontStyles.Normal);
            text.alignment = TextAlignmentOptions.Left;
            H.SetRect(text.gameObject, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(12f, 0f), new Vector2(100f, 40f));

            GameObject row = H.NewUi("Resources", side.transform);
            H.SetRect(row, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-8f, 0f), new Vector2(288f, 96f));
            var layout = row.AddComponent<HorizontalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = false;
            layout.childControlHeight = false;
            layout.childForceExpandWidth = false;
            layout.childForceExpandHeight = false;

            var slots = new Object[ResourceBundle.AllTypes.Count];
            for (int i = 0; i < slots.Length; i++)
            {
                slots[i] = BuildSlot(row.transform, ResourceBundle.AllTypes[i]);
            }

            var view = side.AddComponent<ResourceBundleView>();
            var so = new SerializedObject(view);
            SerializedProperty array = so.FindProperty("slots");
            array.arraySize = slots.Length;
            for (int i = 0; i < slots.Length; i++)
            {
                array.GetArrayElementAtIndex(i).objectReferenceValue = slots[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        private static ResourceSlotView BuildSlot(Transform parent, ResourceType type)
        {
            GameObject slot = H.NewUi($"Slot_{type}", parent);
            ((RectTransform)slot.transform).sizeDelta = new Vector2(57f, 92f);

            GameObject icon = H.NewUi("Icon", slot.transform);
            H.SetRect(icon, TopCenter, TopCenter, new Vector2(0f, -2f), new Vector2(54f, 54f));
            var image = icon.AddComponent<Image>();
            image.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{IconFolder}/{type.ToString().ToLowerInvariant()}.png");
            image.preserveAspect = true;
            image.raycastTarget = false;

            TMP_Text amount = H.NewText("Amount", slot.transform, "0", 28f, Color.white, FontStyles.Bold);
            H.SetRect(amount.gameObject, BottomCenter, BottomCenter, Vector2.zero, new Vector2(56f, 34f));

            var view = slot.AddComponent<ResourceSlotView>();
            Wire(view, ("icon", image), ("amountText", amount));
            var so = new SerializedObject(view);
            so.FindProperty("type").enumValueIndex = (int)type;
            so.FindProperty("pulseOnChange").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
            return view;
        }

        // ---------------------------------------------------------------- window

        private static void BuildPanel()
        {
            GameObject root = H.NewUi("ChatPanel", null);
            H.Stretch((RectTransform)root.transform);

            GameObject window = H.NewUi("Window", root.transform);
            var right = new Vector2(1f, 0f);
            H.SetRect(window, right, right, new Vector2(-24f, WindowBottom), new Vector2(WindowWidth, 0f));
            // Stretched, so on wide screens it gets shorter instead of covering the dice button.
            var windowRect = (RectTransform)window.transform;
            windowRect.anchorMax = Vector2.one;
            windowRect.offsetMax = new Vector2(-24f, -WindowTop);
            window.AddComponent<Image>().color = WindowColor;

            float inner = WindowWidth - 2f * Margin;
            TMP_Text header = H.NewText("Header", window.transform, "Negociando", 28f, Color.white, FontStyles.Bold);
            header.alignment = TextAlignmentOptions.Left;
            H.SetRect(header.gameObject, TopLeft, TopLeft, new Vector2(Margin, -8f), new Vector2(inner - 60f, 48f));

            Button close = H.NewButton("CloseButton", window.transform, "X");
            H.SetRect(close.gameObject, Vector2.one, Vector2.one, new Vector2(-10f, -10f), new Vector2(44f, 44f));
            close.GetComponentInChildren<TMP_Text>().fontSize = 24f;

            ScrollRect scroll = BuildScroll(window.transform);

            TMP_Text typing = H.NewText("Typing", window.transform, "Bot está escribiendo...", 20f, Color.white, FontStyles.Italic);
            TMP_Text notice = H.NewText("Notice", window.transform, NegotiationChat.NotYourTurn, 20f, NoticeColor, FontStyles.Italic);
            foreach (TMP_Text line in new[] { typing, notice })
            {
                line.alignment = TextAlignmentOptions.Left;
                H.SetRect(line.gameObject, Vector2.zero, Vector2.zero, new Vector2(Margin, 80f), new Vector2(inner, 28f));
            }

            var typingView = typing.gameObject.AddComponent<TypingIndicator>();
            Wire(typingView, ("label", typing));
            typing.gameObject.SetActive(false);
            notice.gameObject.SetActive(false);

            GameObject inputObject = TMP_DefaultControls.CreateInputField(new TMP_DefaultControls.Resources
            {
                inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd")
            });
            inputObject.name = "Input";
            inputObject.transform.SetParent(window.transform, false);
            H.SetRect(inputObject, Vector2.zero, Vector2.zero, new Vector2(Margin, 14f), new Vector2(inner - 140f, 58f));
            inputObject.GetComponent<Image>().color = FieldColor;
            var input = inputObject.GetComponent<TMP_InputField>();
            input.lineType = TMP_InputField.LineType.SingleLine;   // so Enter sends
            input.characterLimit = MaxMessageLength;
            input.richText = false;
            input.pointSize = 24f;
            ((TMP_Text)input.placeholder).text = "te doy 2 trigo por 1 mineral";

            Button send = H.NewButton("SendButton", window.transform, "Enviar");
            H.SetRect(send.gameObject, right, right, new Vector2(-Margin, 14f), new Vector2(128f, 58f));
            send.GetComponentInChildren<TMP_Text>().fontSize = 26f;

            var popup = (GameObject)PrefabUtility.InstantiatePrefab(
                AssetDatabase.LoadAssetAtPath<GameObject>(PopupPath), window.transform);

            Wire(root.AddComponent<ChatPanel>(),
                ("window", window), ("header", header), ("closeButton", close), ("scroll", scroll), ("input", input),
                ("sendButton", send), ("notice", notice), ("typing", typingView), ("popup", popup.GetComponent<TradeOfferPopup>()),
                ("humanBubble", LoadBubble(HumanBubblePath)), ("botBubble", LoadBubble(BotBubblePath)),
                ("systemBubble", LoadBubble(SystemBubblePath)));
            window.SetActive(false);
            Save(root, PanelPath);
        }

        private static ScrollRect BuildScroll(Transform parent)
        {
            GameObject view = H.NewUi("Messages", parent);
            var viewRect = (RectTransform)view.transform;
            H.Stretch(viewRect);
            viewRect.offsetMin = new Vector2(Margin, 114f);
            viewRect.offsetMax = new Vector2(-Margin, -60f);
            view.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.35f);   // also catches the mouse wheel
            view.AddComponent<RectMask2D>();

            GameObject content = H.NewUi("Content", view.transform);
            var rect = (RectTransform)content.transform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = Vector2.one;
            rect.pivot = TopCenter;
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = Vector2.zero;
            var column = content.AddComponent<VerticalLayoutGroup>();
            SetUpLayout(column, TextAnchor.UpperCenter, 8f, new RectOffset(10, 10, 10, 10));
            column.childForceExpandWidth = true;
            content.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var scroll = view.AddComponent<ScrollRect>();
            scroll.content = rect;
            scroll.viewport = viewRect;
            scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 30f;
            return scroll;
        }

        // ---------------------------------------------------------------- helpers

        private static ChatMessageView LoadBubble(string path) =>
            AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<ChatMessageView>();

        private static Button NewColorButton(string name, Transform parent, string label, Color color)
        {
            Button button = H.NewButton(name, parent, label);
            button.GetComponent<Image>().color = color;
            button.GetComponentInChildren<TMP_Text>().fontSize = 28f;
            return button;
        }

        private static void Wire(Object target, params (string Field, Object Value)[] references)
        {
            var so = new SerializedObject(target);
            foreach ((string field, Object value) in references)
            {
                so.FindProperty(field).objectReferenceValue = value;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Save(GameObject root, string path)
        {
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }
    }
}
