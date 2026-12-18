using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AwesomeTaskManager.Data;
using AwesomeTaskManager.Editor;
using AwesomeTaskManager.Next;
using AwesomeTaskManager.UI;
using UnityEditor;
using UnityEngine;

namespace AwesomeTaskManager.Next.UI
{
    /// <summary>
    /// In-Editor AI Kanban & Notes Assistant Window for Awesome Task Manager Next.
    /// Provides AI task generation, subtask breakdown, devlog notes creation, sprint health metrics, and agent configuration.
    /// </summary>
    public class ATMNextAssistantWindow : EditorWindow
    {
        private enum Tab
        {
            Welcome = 0,
            TaskGenerator = 1,
            SubtaskBreakdown = 2,
            DevlogWriter = 3,
            SprintHealth = 4,
            AgentSetup = 5
        }

        private Tab _currentTab = Tab.Welcome;
        private Vector2 _scrollPos;
        private Vector2 _tabBarScrollPos;
        private bool _tabBarOverflow;
        private Vector2 _agentSetupScroll;
        private string _toolSearchQuery = "";
        private SaveData _data;
        private SaveData _cardSnapshotData;
        private double _cardSnapshotTime;
        private bool _cardSnapshotInvalidated = true;
        private List<TaskCard> _snapshotCards;
        private string[] _snapshotCardTitles;
        private Dictionary<string, TaskCard> _snapshotCardsById;
        private readonly Dictionary<string, Vector2> _textAreaScrolls = new Dictionary<string, Vector2>();
        private readonly Dictionary<string, float> _textAreaWidths = new Dictionary<string, float>();
        private readonly Dictionary<string, (int cursor, int selectIndex, string text)> _textAreaCursorStates = new Dictionary<string, (int cursor, int selectIndex, string text)>();
        private static FieldInfo s_RecycledEditorField;
        private static bool s_RecycledEditorFieldResolved;
        private static readonly Dictionary<GUIStyle, GUIStyle> _wrappedStyles = new Dictionary<GUIStyle, GUIStyle>();
        private static readonly Dictionary<GUIStyle, GUIStyle> _rightAlignedStyles = new Dictionary<GUIStyle, GUIStyle>();

        private float ContentWidth
        {
            get
            {
                GUIStyle scrollbar = GUI.skin.verticalScrollbar;
                float scrollbarWidth = scrollbar.fixedWidth > 0f ? scrollbar.fixedWidth : 15f;
                return Mathf.Max(0f, position.width - scrollbarWidth - scrollbar.margin.horizontal - 16f);
            }
        }

        private bool NarrowLayout => ContentWidth < 360f;

        private static readonly (string CategoryName, (string Name, string Description)[] Tools)[] _availableToolCatalog = new[]
        {
            ("📋 Boards & Columns", new[]
            {
                ("atm_get_boards", "Inspect all boards, columns, and cards"),
                ("atm_create_board", "Create new task boards"),
                ("atm_delete_board", "Delete boards (requires confirm)"),
                ("atm_create_column", "Create new columns in boards"),
                ("atm_move_column", "Move columns across boards or reorder"),
                ("atm_clone_column", "Clone/duplicate columns to boards"),
                ("atm_reorder_column", "Reorder columns left/right/first/last"),
                ("atm_delete_column", "Delete columns (requires confirm)"),
                ("atm_set_active_board", "Switch the active board in the editor"),
                ("atm_set_filter", "Filter tasks by category/assignee/priority/search"),
                ("atm_get_filter", "Inspect active filter settings on the board"),
                ("atm_delete_all_tasks_in_column", "Bulk clear columns (requires confirm)"),
                ("atm_move_all_tasks_between_boards", "Bulk move tasks (requires confirm)")
            }),
            ("🃏 Tasks & Cards", new[]
            {
                ("atm_create_task", "Create new task cards with checklists"),
                ("atm_bulk_create_tasks", "Import dozens of cards at once"),
                ("atm_update_task", "Update task properties or mark complete"),
                ("atm_bulk_update_tasks", "Bulk update multiple task properties/assignees"),
                ("atm_move_task", "Move cards across columns/boards"),
                ("atm_bulk_move_tasks", "Bulk move multiple cards at once"),
                ("atm_clone_task", "Clone/duplicate a card to column/board"),
                ("atm_bulk_clone_tasks", "Bulk duplicate cards across columns/boards"),
                ("atm_reorder_task", "Reorder cards up/down in column"),
                ("atm_delete_task", "Remove task cards (requires confirm)"),
                ("atm_bulk_delete_tasks", "Bulk delete task cards (requires confirm)"),
                ("atm_manage_checklist", "Add, toggle, or remove checklist items"),
                ("atm_search", "Search tasks, checklists, notes, categories, assignees, boards, columns, and ATM tools")
            }),
            ("🏷 Categories & Assignees", new[]
            {
                ("atm_create_category", "Create new category tags with colors"),
                ("atm_get_categories", "List all categories and color indices"),
                ("atm_delete_category", "Delete a category (requires confirm)"),
                ("atm_create_assignee", "Create team members / assignees"),
                ("atm_get_assignees", "List all assignees with IDs and styles"),
                ("atm_delete_assignee", "Delete an assignee (requires confirm)")
            }),
            ("🌿 Hierarchical Subtasks & Epics", new[]
            {
                ("atm_create_subtask", "Create child tasks linked to a parent"),
                ("atm_link_subtask", "Link existing card as child to parent"),
                ("atm_unlink_subtask", "Remove parent-child link between cards"),
                ("atm_convert_checklist_to_subtasks", "Convert checklist items to cards"),
                ("atm_get_subtasks", "Query parent/child relationships"),
                ("atm_create_epic_hierarchy", "Create parent + multiple children at once")
            }),
            ("📝 Notes & Devlogs", new[]
            {
                ("atm_get_notes", "List all Quick Notes and folders"),
                ("atm_create_note", "Write devlogs and architecture notes"),
                ("atm_bulk_create_notes", "Batch create notes across folders"),
                ("atm_update_note", "Edit existing Quick Notes"),
                ("atm_bulk_update_notes", "Bulk update content, folders, tags, colors"),
                ("atm_bulk_move_notes", "Bulk move notes to target folders"),
                ("atm_delete_note", "Delete notes (requires confirm)"),
                ("atm_bulk_delete_notes", "Bulk delete notes (requires confirm)"),
                ("atm_generate_devlog", "Auto-compile 'Done' tasks into a note"),
                ("atm_link_item", "Link notes, URLs, or assets to cards"),
                ("atm_bulk_link_items", "Bulk link multiple notes/URLs/assets to cards")
            }),
            ("📊 Sprint Analytics & Health", new[]
            {
                ("atm_get_project_summary", "Get sprint completion analytics")
            })
        };

        private void OnEnable()
        {
            wantsMouseMove = true;
            LoadData();
            if (!EditorPrefs.HasKey("ATMNext_FirstRun"))
            {
                _currentTab = Tab.Welcome;
                EditorPrefs.SetBool("ATMNext_FirstRun", true);
            }
        }

        public void LoadData()
        {
            _data = ATMNextService.GetData();
            if (_data != null && _data.themes != null && _data.themes.Count > 0)
            {
                int themeIdx = Mathf.Clamp(_data.currentThemeIndex, 0, _data.themes.Count - 1);
                TBStyles.ApplyTheme(_data.themes[themeIdx]);
                TBStyles.InvalidateCache();
            }
            Repaint();
        }

        // Task Generator fields
        private string _selectedBoardName = "";
        private string _selectedColumnName = "";
        private string _manualTaskTitle = "";
        private string _manualTaskDesc = "";
        private string _manualTaskCategory = "Code";
        private int _manualTaskPriority = 2; // Medium
        private string _manualChecklistRaw = "";

        // Subtask Breakdown fields
        private int _selectedCardIndex = 0;
        private string _newSubtaskText = "";
        private string _newSubtaskCardDesc = "";
        private string _newSubtaskCardCategory = "Code";
        private int _newSubtaskCardPriority = 2;

        // Devlog Writer fields
        private string _devlogTitle = "Sprint Update";
        private string _devlogContent = "";
        private string _devlogFolderName = "AI Devlogs";
        private string _devlogTags = "Devlog, Sprint";

        // AI Importer fields
        private string _aiResponseJson = "";
        private string _aiChecklistInput = "";

        private void ProcessAiJsonImport()
        {
            if (string.IsNullOrWhiteSpace(_aiResponseJson)) return;

            string json = _aiResponseJson.Trim();
            try
            {
                if (json.StartsWith("["))
                {
                    // It's a list of tasks
                    var wrapped = JsonUtility.FromJson<AiTaskListWrapper>("{\"items\":" + json + "}");
                    if (wrapped.items != null)
                    {
                        foreach (var t in wrapped.items)
                        {
                            ATMNextService.CreateCard(_selectedBoardName, t.column, t.title, t.description, t.category, t.priority, checklist: t.checklist);
                        }
                        ShowNotification(new GUIContent($"Imported {wrapped.items.Count} tasks!"));
                        _aiResponseJson = "";
                    }
                }
                else if (json.StartsWith("{"))
                {
                    // It's an Epic
                    var epic = JsonUtility.FromJson<AiEpicData>(json);
                    if (!string.IsNullOrEmpty(epic.epicTitle))
                    {
                        var subs = epic.subtasks?.Select(s => new ATMNextService.SubtaskDefinition
                        {
                            title = s.title,
                            description = s.description,
                            category = s.category,
                            priority = s.priority,
                            checklist = s.checklist
                        }).ToList() ?? new List<ATMNextService.SubtaskDefinition>();
                        ATMNextService.CreateHierarchicalTask(_selectedBoardName, _selectedColumnName, epic.epicTitle, epic.description, epic.category, epic.priority, subs);
                        ShowNotification(new GUIContent("Imported Epic and subtasks!"));
                        _aiResponseJson = "";
                    }
                }
                else
                {
                    ShowNotification(new GUIContent("Invalid JSON format. Expected { or ["));
                }
            }
            catch (Exception e)
            {
                Debug.LogError("[ATM Next] Failed to parse AI JSON: " + e.Message);
                ShowNotification(new GUIContent("Import failed. Check Console."));
            }
        }

        [Serializable]
        private struct AiTaskData
        {
            public string title;
            public string column;
            public string category;
            public int priority;
            public string description;
            public List<string> checklist;
        }

        [Serializable]
        private struct AiTaskListWrapper
        {
            public List<AiTaskData> items;
        }

        [Serializable]
        private struct AiEpicData
        {
            public string epicTitle;
            public string category;
            public int priority;
            public string description;
            public List<AiTaskData> subtasks;
        }

        [MenuItem("Tools/Awesome Task Manager Next (AI)", false, 20)]
        public static void ShowWindow()
        {
            var window = GetWindow<ATMNextAssistantWindow>("ATM Next (AI)");
            window.minSize = new Vector2(260, 320);
            window.Show();
        }

        private void OnGUI()
        {
            float originalLabelWidth = EditorGUIUtility.labelWidth;
            EditorGUIUtility.labelWidth = Mathf.Clamp(ContentWidth * 0.38f, 80f, 150f);
            try
            {
                DrawAssistantWindow();
            }
            finally
            {
                EditorGUIUtility.labelWidth = originalLabelWidth;
            }
        }

        private void DrawAssistantWindow()
        {
            using var _scrollbarTheme = ThemedScrollbars.Begin();
            if (_data == null) LoadData();

            if (Event.current.type == EventType.Repaint)
            {
                TBStyles.DrawCanvasBackground(new Rect(0, 0, position.width, position.height), TBStyles.CardDetailBg, true);
            }

            DrawHeader();
            DrawTabBar();

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, GUI.skin.scrollView);
            EditorGUILayout.Space(10);

            switch (_currentTab)
            {
                case Tab.Welcome:
                    DrawWelcomeTab();
                    break;
                case Tab.TaskGenerator:
                    DrawTaskGeneratorTab();
                    break;
                case Tab.SubtaskBreakdown:
                    DrawSubtaskBreakdownTab();
                    break;
                case Tab.DevlogWriter:
                    DrawDevlogWriterTab();
                    break;
                case Tab.SprintHealth:
                    DrawSprintHealthTab();
                    break;
                case Tab.AgentSetup:
                    DrawAgentSetupTab();
                    break;
            }

            EditorGUILayout.EndScrollView();
            DrawFooter();

            ThemedTooltip.Draw(this);
        }

        private void DrawHeader()
        {
            var headerRect = EditorGUILayout.BeginVertical(GUILayout.MinHeight(56));
            if (Event.current.type == EventType.Repaint)
            {
                TBStyles.DrawGlassPanel(headerRect, TBStyles.TopBarBg, EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, 0.08f) : new Color(1f, 1f, 1f, 0.35f), false);
                EditorGUI.DrawRect(new Rect(headerRect.x, headerRect.yMax - 1, headerRect.width, 1), EditorGUIUtility.isProSkin ? new Color(0f, 0f, 0f, 0.35f) : new Color(0f, 0f, 0f, 0.12f));
            }

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(10);
            
            // Robot Icon
            EditorGUILayout.BeginVertical(GUILayout.Width(32));
            GUILayout.Space(13);
            GUILayout.Label("🤖", GUILayout.Width(30), GUILayout.Height(30));
            EditorGUILayout.EndVertical();
            
            // Title and Subtitle
            EditorGUILayout.BeginVertical();
            GUILayout.Space(8);
            const string fullTitle = "Awesome Task Manager Next";
            string title = ContentWidth > TBStyles.AssistantHeader.CalcSize(new GUIContent(fullTitle)).x + 54f ? fullTitle : "ATM Next";
            ThemedTooltip.Label(new GUIContent(title, "Advanced AI-powered task management extension for Awesome Task Manager."), Wrap(TBStyles.AssistantHeader));
            GUILayout.Label("AI-Powered Kanban Boards, Smart Checklists & Markdown Notes", Wrap(EditorStyles.wordWrappedMiniLabel));
            EditorGUILayout.EndVertical();
            
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.EndVertical();
            GUILayout.Space(2);
        }

        private void DrawTabBar()
        {
            float tabBarHeight = TabBarHeight(_tabBarOverflow);
            float tabBarContentWidth = 0f;
            var tabScope = EditorGUILayout.BeginVertical(GUILayout.Height(tabBarHeight));
            if (Event.current.type == EventType.Repaint)
            {
                TBStyles.DrawGlassPanel(tabScope, TBStyles.TopBarBg, EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, 0.05f) : new Color(1f, 1f, 1f, 0.2f), false);
                EditorGUI.DrawRect(new Rect(tabScope.x, tabScope.yMax - 1, tabScope.width, 1), EditorGUIUtility.isProSkin ? new Color(0f, 0f, 0f, 0.3f) : new Color(0f, 0f, 0f, 0.1f));
            }

            using (var tabScroll = new EditorGUILayout.ScrollViewScope(_tabBarScrollPos, false, false, GUI.skin.horizontalScrollbar, GUIStyle.none, GUIStyle.none, GUILayout.Height(tabBarHeight)))
            {
                _tabBarScrollPos = tabScroll.scrollPosition;
                using (var tabRow = new EditorGUILayout.HorizontalScope(GUILayout.ExpandWidth(true)))
                {
                    tabBarContentWidth = tabRow.rect.width;
                    GUILayout.Space(5);
                    if (ThemedTooltip.Button(new GUIContent("👋 Intro", "Overview of AI Assistant capabilities and how it integrates with your workflow."), _currentTab == Tab.Welcome ? TBStyles.TabActive : TBStyles.TabInactive, GUILayout.Height(26)))
                    {
                        SetCurrentTab(Tab.Welcome);
                        GUIUtility.ExitGUI();
                    }
                    if (ThemedTooltip.Button(new GUIContent($"{TBStyles.BoardTabIcon} Generator", "Create new task cards manually or copy AI prompt templates to generate structured task lists."), _currentTab == Tab.TaskGenerator ? TBStyles.TabActive : TBStyles.TabInactive, GUILayout.Height(26)))
                    {
                        SetCurrentTab(Tab.TaskGenerator);
                        GUIUtility.ExitGUI();
                    }
                    if (ThemedTooltip.Button(new GUIContent($"{TBStyles.ChildLinkIcon} Subtasks", "Break down large tasks into smaller subtasks, link cards into hierarchies, and manage checklists."), _currentTab == Tab.SubtaskBreakdown ? TBStyles.TabActive : TBStyles.TabInactive, GUILayout.Height(26)))
                    {
                        SetCurrentTab(Tab.SubtaskBreakdown);
                        GUIUtility.ExitGUI();
                    }
                    if (ThemedTooltip.Button(new GUIContent($"{TBStyles.NotesTabIcon} Devlog", "Write devlogs, release notes, or architecture summaries. Use AI prompts to summarize your sprint."), _currentTab == Tab.DevlogWriter ? TBStyles.TabActive : TBStyles.TabInactive, GUILayout.Height(26)))
                    {
                        SetCurrentTab(Tab.DevlogWriter);
                        GUIUtility.ExitGUI();
                    }
                    if (ThemedTooltip.Button(new GUIContent($"{TBStyles.PriorityFilterIcon} Health", "View overall sprint progress, completion percentages, and board statistics."), _currentTab == Tab.SprintHealth ? TBStyles.TabActive : TBStyles.TabInactive, GUILayout.Height(26)))
                    {
                        SetCurrentTab(Tab.SprintHealth);
                        GUIUtility.ExitGUI();
                    }
                    if (ThemedTooltip.Button(new GUIContent($"{TBStyles.StyleTabIcon} Setup", "Configure AI agent integration, update guidelines, and view available MCP tools."), _currentTab == Tab.AgentSetup ? TBStyles.TabActive : TBStyles.TabInactive, GUILayout.Height(26)))
                    {
                        SetCurrentTab(Tab.AgentSetup);
                        GUIUtility.ExitGUI();
                    }
                    GUILayout.Space(5);
                }
            }

            UpdateTabBarOverflow(ref _tabBarOverflow, tabBarContentWidth, tabScope.width);
            EditorGUILayout.EndVertical();
        }

        private void SetCurrentTab(Tab tab)
        {
            if (_currentTab == tab) return;
            _currentTab = tab;
            InvalidateCardSnapshot();
        }

        private void RefreshCardSnapshotIfNeeded()
        {
            bool isLayoutEvent = Event.current.type == EventType.Layout;
            double now = EditorApplication.timeSinceStartup;
            bool shouldRefresh = _cardSnapshotData == null ||
                                 (isLayoutEvent && (_cardSnapshotInvalidated || now - _cardSnapshotTime >= 1d));
            if (!shouldRefresh)
            {
                return;
            }

            _cardSnapshotData = ATMNextService.GetData();
            _snapshotCards = new List<TaskCard>();
            _snapshotCardsById = new Dictionary<string, TaskCard>();
            if (_cardSnapshotData.boards != null)
            {
                foreach (var board in _cardSnapshotData.boards)
                {
                    if (board?.columns == null) continue;
                    foreach (var column in board.columns)
                    {
                        if (column?.cards == null) continue;
                        foreach (var taskCard in column.cards)
                        {
                            if (taskCard == null) continue;
                            _snapshotCards.Add(taskCard);
                            if (!string.IsNullOrEmpty(taskCard.id) && !_snapshotCardsById.ContainsKey(taskCard.id))
                            {
                                _snapshotCardsById.Add(taskCard.id, taskCard);
                            }
                        }
                    }
                }
            }

            _snapshotCardTitles = _snapshotCards.Select(c => $"[{c.category}] {c.title}").ToArray();
            _cardSnapshotTime = now;
            _cardSnapshotInvalidated = false;
        }

        private void InvalidateCardSnapshot()
        {
            _cardSnapshotInvalidated = true;
            Repaint();
        }

        private string DrawScrollableTextArea(string id, string text, float height)
        {
            if (!_textAreaScrolls.TryGetValue(id, out Vector2 scrollPosition))
            {
                scrollPosition = Vector2.zero;
            }

            Rect viewportRect = GUILayoutUtility.GetRect(
                GUIContent.none,
                GUIStyle.none,
                GUILayout.Height(height),
                GUILayout.MinWidth(0f),
                GUILayout.ExpandWidth(true));
            if (Event.current.type != EventType.Layout && viewportRect.width > 1f)
            {
                _textAreaWidths[id] = viewportRect.width;
            }
            else if (viewportRect.width <= 1f && _textAreaWidths.TryGetValue(id, out float cachedWidth))
            {
                viewportRect.width = cachedWidth;
            }

            string currentText = text ?? string.Empty;
            GUIStyle textStyle = TBStyles.CardTextArea;
            float contentWidth = Mathf.Max(1f, viewportRect.width);
            float contentHeight = Mathf.Max(height, textStyle.CalcHeight(new GUIContent(currentText), contentWidth));
            if (contentHeight > height)
            {
                GUIStyle scrollbarStyle = GUI.skin.verticalScrollbar;
                float scrollbarWidth = Mathf.Max(scrollbarStyle.fixedWidth, scrollbarStyle.CalcSize(GUIContent.none).x);
                if (scrollbarWidth <= 0f)
                {
                    scrollbarWidth = 16f;
                }

                scrollbarWidth += scrollbarStyle.margin.horizontal;
                contentWidth = Mathf.Max(1f, viewportRect.width - scrollbarWidth);
                contentHeight = Mathf.Max(height, textStyle.CalcHeight(new GUIContent(currentText), contentWidth));
            }

            Rect textAreaRect = new Rect(0f, 0f, contentWidth, contentHeight);
            scrollPosition = GUI.BeginScrollView(
                viewportRect,
                scrollPosition,
                textAreaRect,
                false,
                false,
                GUIStyle.none,
                GUI.skin.verticalScrollbar);
            GUI.SetNextControlName(id);
            string updatedText = EditorGUI.TextArea(textAreaRect, currentText, textStyle);

            if (GUI.GetNameOfFocusedControl() == id)
            {
                TextEditor textEditor = GetActiveTextEditor();
                if (textEditor != null)
                {
                    int cursor = textEditor.cursorIndex;
                    int selectIndex = textEditor.selectIndex;
                    currentText = updatedText ?? string.Empty;
                    bool stateChanged = !_textAreaCursorStates.TryGetValue(id, out var previousState) ||
                                        previousState.cursor != cursor ||
                                        previousState.selectIndex != selectIndex ||
                                        previousState.text != currentText;
                    Event currentEvent = Event.current;
                    bool isKeyEvent = currentEvent.isKey || currentEvent.type == EventType.KeyDown || currentEvent.type == EventType.KeyUp;
                    bool isMouseInTextArea = (currentEvent.type == EventType.MouseDown || currentEvent.type == EventType.MouseDrag) &&
                                             textAreaRect.Contains(currentEvent.mousePosition);

                    if (currentEvent.type != EventType.Layout && (stateChanged || isKeyEvent || isMouseInTextArea))
                    {
                        float targetScrollY = CardDetailWindow.CalculateCursorScrollY(
                            scrollPosition.y,
                            height,
                            textAreaRect,
                            currentText,
                            cursor,
                            textStyle);
                        if (Mathf.Abs(targetScrollY - scrollPosition.y) > 0.01f)
                        {
                            scrollPosition.y = targetScrollY;
                            Repaint();
                        }

                        _textAreaCursorStates[id] = (cursor, selectIndex, currentText);
                    }
                }
            }
            else
            {
                _textAreaCursorStates.Remove(id);
            }

            GUI.EndScrollView();

            _textAreaScrolls[id] = scrollPosition;
            return updatedText;
        }

        private static TextEditor GetActiveTextEditor()
        {
            try
            {
                if (!s_RecycledEditorFieldResolved)
                {
                    const BindingFlags flags = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
                    s_RecycledEditorField = typeof(EditorGUI).GetField("s_RecycledEditor", flags)
                                            ?? typeof(EditorGUI).GetField("activeEditor", flags)
                                            ?? typeof(EditorGUI).GetField("s_ActiveEditor", flags)
                                            ?? typeof(GUI).GetField("s_RecycledEditor", flags)
                                            ?? typeof(GUI).GetField("activeEditor", flags)
                                            ?? typeof(GUI).GetField("s_ActiveEditor", flags)
                                            ?? typeof(EditorGUIUtility).GetField("s_RecycledEditor", flags);
                    s_RecycledEditorFieldResolved = true;
                }

                int keyboardControl = GUIUtility.keyboardControl;
                if (keyboardControl == 0) return null;

                TextEditor recycledEditor = s_RecycledEditorField?.GetValue(null) as TextEditor;
                if (recycledEditor != null && recycledEditor.controlID == keyboardControl)
                {
                    return recycledEditor;
                }

                return GUIUtility.GetStateObject(typeof(TextEditor), keyboardControl) as TextEditor;
            }
            catch
            {
                return null;
            }
        }

        private static GUIStyle Wrap(GUIStyle source)
        {
            if (source == null) return null;
            if (_wrappedStyles.TryGetValue(source, out GUIStyle wrapped)) return wrapped;
            wrapped = new GUIStyle(source)
            {
                wordWrap = true,
                fixedHeight = 0f
            };
            _wrappedStyles[source] = wrapped;
            return wrapped;
        }

        private static GUIStyle WrapButton()
        {
            return Wrap(TBStyles.StandardButton);
        }

        private static GUIStyle AlignRight(GUIStyle source)
        {
            if (source == null) return null;
            if (_rightAlignedStyles.TryGetValue(source, out GUIStyle aligned)) return aligned;
            aligned = new GUIStyle(source)
            {
                alignment = TextAnchor.MiddleRight
            };
            _rightAlignedStyles[source] = aligned;
            return aligned;
        }

        private void BeginFieldRow(GUIContent label)
        {
            if (NarrowLayout)
            {
                ThemedTooltip.Label(label, Wrap(EditorStyles.wordWrappedMiniLabel), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true));
            }

            EditorGUILayout.BeginHorizontal();
            if (!NarrowLayout)
            {
                ThemedTooltip.Label(label, null, GUILayout.Width(EditorGUIUtility.labelWidth));
            }
        }

        private static void EndFieldRow()
        {
            EditorGUILayout.EndHorizontal();
        }

        private int DrawPrioritySlider(GUIContent label, int value, string tooltip)
        {
            if (NarrowLayout)
            {
                ThemedTooltip.Label(label, Wrap(EditorStyles.wordWrappedMiniLabel), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true));
                return TBStyles.DrawThemedIntSlider(GUIContent.none, value, 0, 4, tooltip);
            }

            return TBStyles.DrawThemedIntSlider(label, value, 0, 4, tooltip);
        }

        private void DrawStatRow(string label, string value, string tooltip)
        {
            if (!NarrowLayout)
            {
                ThemedTooltip.LabelField(label, value, tooltip);
                return;
            }

            EditorGUILayout.BeginHorizontal();
            ThemedTooltip.Label(new GUIContent(label, tooltip), Wrap(EditorStyles.wordWrappedMiniLabel), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true));
            ThemedTooltip.Label(new GUIContent(value, tooltip), AlignRight(EditorStyles.miniLabel), GUILayout.ExpandWidth(false));
            EditorGUILayout.EndHorizontal();
        }

        private bool RowFits(GUIStyle style, params string[] labels)
        {
            if (style == null || labels == null || labels.Length == 0) return true;
            float requiredWidth = EditorGUIUtility.standardVerticalSpacing * (labels.Length - 1);
            foreach (string label in labels)
            {
                requiredWidth += style.CalcSize(new GUIContent(label ?? "")).x + style.margin.horizontal;
            }
            return requiredWidth <= ContentWidth;
        }

        private static void BeginAdaptiveRow(bool stack)
        {
            if (stack) EditorGUILayout.BeginVertical();
            else EditorGUILayout.BeginHorizontal();
        }

        private static void EndAdaptiveRow(bool stack)
        {
            if (stack) EditorGUILayout.EndVertical();
            else EditorGUILayout.EndHorizontal();
        }

        private static float TabBarHeight(bool overflowing)
        {
            if (!overflowing) return 32f;
            GUIStyle bar = GUI.skin.horizontalScrollbar;
            float barHeight = bar.fixedHeight > 0f ? bar.fixedHeight : 13f;
            return 32f + barHeight + bar.margin.top + 1f;
        }

        private void UpdateTabBarOverflow(ref bool overflowing, float contentWidth, float viewWidth)
        {
            if (Event.current.type != EventType.Repaint || contentWidth <= 0f || viewWidth <= 0f) return;
            bool nowOverflowing = contentWidth > viewWidth + 0.5f;
            if (nowOverflowing == overflowing) return;
            overflowing = nowOverflowing;
            Repaint();
        }

        private void DrawWelcomeTab()
        {
            GUILayout.Label("👋 Welcome to Awesome Task Manager Next!", Wrap(EditorStyles.boldLabel));
            EditorGUILayout.HelpBox("This extension bridges Unity with AI Coding Agents (Junie, Claude, Cursor) and provides smart automation tools for your Kanban boards.", MessageType.Info);

            EditorGUILayout.Space(8);
            EditorGUILayout.HelpBox("💬 100% Chat-Driven Workflow:\nALL features (creating boards, task generation, bulk GDD imports, subtask breakdowns, checklist synchronization, note writing, sprint health analytics, and devlogs) can and should be done directly through chat with your AI assistant!\n\nSimply ask your AI in plain language to manage your boards, break down features, or write notes. This works via Unity CLI & MCP (Recommended) or via the External AI Bridge (Junie, Cursor, Rider) when the Editor is open.\n\nThe manual Generator, Subtasks, and Devlog tabs in this window are provided here in case you want to manually create tasks, inspect hierarchies, or copy prompt templates with the help of AI.", MessageType.Info);

            EditorGUILayout.Space(10);
            GUILayout.Label("❓ In-Editor Assistant Tabs Overview:", Wrap(EditorStyles.boldLabel));
            
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                BulletPoint("🤖 AI Task Generator", "A high-speed importer for Game Design Documents (GDD) or feature lists. Use this tab if you want to paste structured JSON or copy prompt templates manually.");
                BulletPoint("🌿 Subtask Breakdown", "An interactive hierarchy manager to break down large tasks into child cards or convert checklists into subtask hierarchies.");
                BulletPoint("📝 Devlog & Docs Writer", "A documentation assistant that drafts Markdown release notes from your completed tasks with 1-click Quick Note saving.");
                BulletPoint("🤝 AI Agents & MCP Setup", "Configures Model Context Protocol (MCP) tool endpoints so your IDE AI agent can read/write tasks and notes directly.");
            }

            EditorGUILayout.Space(10);
            GUILayout.Label("🚀 Getting Started", Wrap(EditorStyles.boldLabel));
            EditorGUILayout.HelpBox("1. Open 'Setup' tab to configure your AI Agent profile and guidelines.\n2. Ask your AI Assistant in chat to read tasks and start planning your sprint.\n3. (Optional) Use the 'Generator', 'Subtasks', or 'Devlog' tabs if you prefer manual UI editing with AI prompts.", MessageType.None);

            EditorGUILayout.Space(8);
            using (new EditorGUILayout.VerticalScope(TBStyles.CardBox))
            {
                GUILayout.Label("🔌 Unity CLI & MCP Integration (Recommended)", Wrap(EditorStyles.miniBoldLabel));
                EditorGUILayout.HelpBox("Unity now recommends using the Unity CLI for MCP integration. It is free and does not require an AI tools subscription.\n" +
                                        "1. Prerequisites (Unity 6+):\n" +
                                        "   - Unity 6 (6000.0) LTS or later, with the Editor open.\n" +
                                        "2. Setup & Configure (run in the project folder):\n" +
                                        "   - Install pipeline: unity pipeline install (check with: unity status)\n" +
                                        "   - Configure client: unity mcp configure <client> (e.g. claude, cursor, vscode, windsurf; list all: unity mcp configure --list)\n" +
                                        "   - (Optional) Install skills: unity skill install <agent-name>\n" +
                                        "3. Start Chatting: Once configured, simply ask your AI agent to manage your tasks or notes, and it will use the available 'atm_' MCP tools automatically.", MessageType.None);
                if (ThemedTooltip.Button(new GUIContent("Open Unity CLI documentation", "Open Unity's Unity CLI and MCP integration documentation."), TBStyles.StandardButton, GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
                {
                    Application.OpenURL("https://docs.unity.com/en-us/unity-cli/replace-mcp-server-unity-cli");
                }
            }
            
            EditorGUILayout.Space(4);
            bool stackWelcomeButtons = !RowFits(TBStyles.StandardButton, "⚙ Go to Setup Screen", "📋 Open Board UI (Alt+Shift+C)");
            BeginAdaptiveRow(stackWelcomeButtons);
            {
                if (ThemedTooltip.Button(new GUIContent("⚙ Go to Setup Screen", "Open the Setup tab to configure your AI Agent profile, inspect MCP tools, and update prompt guidelines."), TBStyles.StandardButton, GUILayout.Height(30), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
                {
                    _currentTab = Tab.AgentSetup;
                    GUIUtility.ExitGUI();
                }

                if (!stackWelcomeButtons) GUILayout.Space(6);

                if (ThemedTooltip.Button(new GUIContent("📋 Open Board UI (Alt+Shift+C)", "Open the main Kanban board window."), TBStyles.StandardButton, GUILayout.Height(30), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
                {
                    EditorApplication.ExecuteMenuItem("Tools/Awesome Task Manager");
                }
            }
            EndAdaptiveRow(stackWelcomeButtons);
            
            GUILayout.Space(10);
            EditorGUILayout.HelpBox("New here? Check the README.md in the package folder for the complete AI guide.", MessageType.Info);
        }

        private void BulletPoint(string title, string description)
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label(" • ", GUILayout.Width(15));
            EditorGUILayout.BeginVertical();
            GUILayout.Label(title, Wrap(EditorStyles.boldLabel));
            GUILayout.Label(description, Wrap(EditorStyles.wordWrappedLabel));
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndHorizontal();
            GUILayout.Space(4);
        }

        private void DrawTaskGeneratorTab()
        {
            GUILayout.Label("🤖 AI Task & Feature Generator", Wrap(EditorStyles.boldLabel));
            EditorGUILayout.HelpBox("💡 AI Chat Tip: You can ask your AI Assistant (Junie, Cursor, Claude) directly in chat to create cards or bulk-generate tasks from your Game Design Document (GDD)!\n\nThis Generator tab and its prompt templates are provided here in case you want to manually create tasks or copy prompts to import tasks with the help of AI.", MessageType.Info);
            var data = _data;
            var boardNames = data.boards.Select(b => b.name).ToArray();

            if (boardNames.Length == 0)
            {
                EditorGUILayout.HelpBox("No boards found. Create a board in Awesome Task Manager first.", MessageType.Info);
                if (ThemedTooltip.Button(new GUIContent("Create Default Board", "Create a new 'My First Board' task board to get started."), WrapButton(), GUILayout.MinHeight(28f), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
                {
                    ATMNextService.CreateBoard("My First Board");
                }
                return;
            }

            BeginFieldRow(new GUIContent("Target Board", "Choose which board to add tasks to."));
            int currentBoardIdx = Array.IndexOf(boardNames, _selectedBoardName);
            if (currentBoardIdx < 0) currentBoardIdx = 0;
            TBStyles.DrawThemedDropdown(currentBoardIdx, boardNames, (idx) => { _selectedBoardName = boardNames[idx]; }, TBStyles.StandardDropdown, "Choose which board to add tasks to.", GUILayout.MinWidth(40f), GUILayout.ExpandWidth(true));
            EndFieldRow();

            var targetBoard = data.boards.FirstOrDefault(b => b.name == _selectedBoardName) ?? data.boards[0];
            var colNames = targetBoard.columns.Select(c => c.title).ToArray();
            
            if (colNames.Length > 0)
            {
                BeginFieldRow(new GUIContent("Target Column", "Choose which column in the board to add tasks to."));
                int currentColIdx = Array.IndexOf(colNames, _selectedColumnName);
                if (currentColIdx < 0) currentColIdx = 0;
                TBStyles.DrawThemedDropdown(currentColIdx, colNames, (idx) => { _selectedColumnName = colNames[idx]; }, TBStyles.StandardDropdown, "Choose which column in the board to add tasks to.", GUILayout.MinWidth(40f), GUILayout.ExpandWidth(true));
                EndFieldRow();
            }

            EditorGUILayout.Space(8);
            GUILayout.Label("Quick Task Creator / AI Importer", Wrap(EditorStyles.boldLabel));

            BeginFieldRow(new GUIContent("Task Title", "Enter a concise title for the new task."));
            _manualTaskTitle = TBStyles.DrawThemedTextField(_manualTaskTitle, GUILayout.MinWidth(0f));
            EndFieldRow();

            BeginFieldRow(new GUIContent("Category", "Specify a category (e.g., Coding, Art, Design) for better organization."));
            _manualTaskCategory = TBStyles.DrawThemedTextField(_manualTaskCategory, GUILayout.MinWidth(0f));
            EndFieldRow();
            
            _manualTaskPriority = DrawPrioritySlider(new GUIContent("Priority (0-4)"), _manualTaskPriority, "Set the importance of this task. 0 is lowest, 4 is highest.");

            ThemedTooltip.Label(new GUIContent("Description:", "Detailed notes or requirements for this task."), Wrap(EditorStyles.wordWrappedMiniLabel));
            using (var scope = new EditorGUILayout.VerticalScope())
            {
                if (Event.current.type == EventType.Repaint)
                {
                    var borderColor = EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, 0.25f) : new Color(0f, 0f, 0f, 0.3f);
                    TBStyles.DrawGlassPanel(scope.rect, TBStyles.DropdownBg, borderColor, false);
                }
                
                GUILayout.Space(2);
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(2);
                _manualTaskDesc = DrawScrollableTextArea("ATMNextTaskDescription", _manualTaskDesc, 50f);
                GUILayout.Space(2);
                EditorGUILayout.EndHorizontal();
                GUILayout.Space(2);
            }

            ThemedTooltip.Label(new GUIContent("Checklist Items (one per line):", "AI can automatically break these down into child cards or you can use them as simple checklist items."), Wrap(EditorStyles.wordWrappedMiniLabel));
            using (var scope = new EditorGUILayout.VerticalScope())
            {
                if (Event.current.type == EventType.Repaint)
                {
                    var borderColor = EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, 0.25f) : new Color(0f, 0f, 0f, 0.3f);
                    TBStyles.DrawGlassPanel(scope.rect, TBStyles.DropdownBg, borderColor, false);
                }
                
                GUILayout.Space(2);
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(2);
                _manualChecklistRaw = DrawScrollableTextArea("ATMNextTaskChecklist", _manualChecklistRaw, 60f);
                GUILayout.Space(2);
                EditorGUILayout.EndHorizontal();
                GUILayout.Space(2);
            }

            if (ThemedTooltip.Button(new GUIContent($"{TBStyles.NewCardIcon} Add Card to Board", "Create a new task card with the specified title, category, and priority on the target board."), WrapButton(), GUILayout.MinHeight(28f), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
            {
                if (!string.IsNullOrWhiteSpace(_manualTaskTitle))
                {
                    var checklist = _manualChecklistRaw
                        .Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => s.Trim().TrimStart('-', '*', '[', ']', ' '))
                        .Where(s => !string.IsNullOrEmpty(s))
                        .ToList();

                    ATMNextService.CreateCard(
                        _selectedBoardName,
                        _selectedColumnName,
                        _manualTaskTitle,
                        _manualTaskDesc,
                        _manualTaskCategory,
                        _manualTaskPriority,
                        checklist: checklist
                    );

                    _manualTaskTitle = "";
                    _manualTaskDesc = "";
                    _manualChecklistRaw = "";
                    GUI.FocusControl(null);
                    ShowNotification(new GUIContent("Task card created!"));
                }
            }

            
            EditorGUILayout.Space(14);
            EditorGUILayout.LabelField("Game Feature / GDD Prompt Templates", Wrap(EditorStyles.boldLabel));
            EditorGUILayout.HelpBox("Copy these prompt templates into your LLM or Junie Pro to generate structured task lists or hierarchical Epics.", MessageType.None);
            
            bool stackGeneratorPrompts = !RowFits(TBStyles.StandardButton, $"{TBStyles.BoardTabIcon} Copy GDD-to-Tasks Prompt", $"{TBStyles.BoardTabIcon} Copy Epic & Subtasks Prompt");
            BeginAdaptiveRow(stackGeneratorPrompts);
            if (ThemedTooltip.Button(new GUIContent($"{TBStyles.BoardTabIcon} Copy GDD-to-Tasks Prompt", "Copy a prompt template to your clipboard that helps an AI turn a Game Design Document into a task list."), WrapButton(), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
            {
                GUIUtility.systemCopyBuffer = ATMNextPromptTemplates.GddToKanbanPrompt;
                ShowNotification(new GUIContent("Prompt template copied to clipboard!"));
            }
            if (ThemedTooltip.Button(new GUIContent($"{TBStyles.BoardTabIcon} Copy Epic & Subtasks Prompt", "Copy a prompt template to your clipboard that helps an AI break down a complex feature into a hierarchical Epic."), WrapButton(), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
            {
                GUIUtility.systemCopyBuffer = ATMNextPromptTemplates.EpicToSubtasksPrompt;
                ShowNotification(new GUIContent("Epic prompt template copied to clipboard!"));
            }
            EndAdaptiveRow(stackGeneratorPrompts);
            EditorGUILayout.Space(14);
            GUILayout.Label("🤖 Bulk AI Importer (JSON)", Wrap(EditorStyles.boldLabel));
            EditorGUILayout.HelpBox("Paste the structured JSON response from an AI (using the prompt templates below) to import multiple tasks or an Epic hierarchy at once.", MessageType.None);
            
            using (var scope = new EditorGUILayout.VerticalScope())
            {
                if (Event.current.type == EventType.Repaint)
                {
                    var borderColor = EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, 0.25f) : new Color(0f, 0f, 0f, 0.3f);
                    TBStyles.DrawGlassPanel(scope.rect, TBStyles.DropdownBg, borderColor, false);
                }
                
                GUILayout.Space(2);
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(2);
                _aiResponseJson = DrawScrollableTextArea("ATMNextAiResponseJson", _aiResponseJson, 80f);
                GUILayout.Space(2);
                EditorGUILayout.EndHorizontal();
                GUILayout.Space(2);
            }

            if (ThemedTooltip.Button(new GUIContent($"{TBStyles.BoardTabIcon} Process & Import AI Response", "Parse the pasted JSON and create all tasks/epics on the target board."), WrapButton(), GUILayout.MinHeight(28f), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
            {
                ProcessAiJsonImport();
            }

           
           
        }

        private void DrawSubtaskBreakdownTab()
        {
            RefreshCardSnapshotIfNeeded();
            GUILayout.Label("🔗 Hierarchical Task Management", Wrap(EditorStyles.boldLabel));
            EditorGUILayout.HelpBox("💡 AI Chat Tip: You can ask your AI Assistant directly in chat to break down complex features into Epics, subtasks, or convert checklists into child task cards!\n\nThis Subtasks tab and its prompt templates are provided here in case you want to manually manage or convert subtasks with the help of AI.", MessageType.Info);
            var allCards = _snapshotCards;

            if (allCards.Count == 0)
            {
                EditorGUILayout.HelpBox("No task cards found across boards.", MessageType.Info);
                return;
            }

            var cardTitles = _snapshotCardTitles;
            BeginFieldRow(new GUIContent("Select Task Card", "Select a task card to view its subtasks and checklist."));
            _selectedCardIndex = Mathf.Clamp(_selectedCardIndex, 0, allCards.Count - 1);
            TBStyles.DrawThemedDropdown(_selectedCardIndex, cardTitles, (idx) => { _selectedCardIndex = idx; }, TBStyles.StandardDropdown, "Select a task card to view its subtasks and checklist.", GUILayout.MinWidth(40f), GUILayout.ExpandWidth(true));
            EndFieldRow();

            var card = allCards[_selectedCardIndex];
            EditorGUILayout.Space(6);

            EditorGUILayout.BeginVertical(TBStyles.CardBox);
            GUILayout.Label(new GUIContent($"{TBStyles.BoardHeaderIcon} Card: {card.title}", "Currently selected task card details."), Wrap(TBStyles.CardTitle));
            if (!string.IsNullOrEmpty(card.description))
                GUILayout.Label(new GUIContent($"Description: {card.description}", card.description), Wrap(EditorStyles.wordWrappedMiniLabel));
            GUILayout.Label($"{TBStyles.CategoryIcon} Category: {card.category} | {TBStyles.PriorityFilterIcon} Priority: {card.priority} | Status: {(card.completed ? TBStyles.CompletedIcon + " Completed" : "⏳ In Progress")}", Wrap(EditorStyles.wordWrappedMiniLabel));

            var parents = allCards.Where(parent => parent.checklistLinkedCardIds != null && parent.checklistLinkedCardIds.Contains(card.id)).ToList();
            if (parents.Count > 0)
            {
                GUILayout.Label($"{TBStyles.ParentLinkIcon} Parent Card(s): {string.Join(", ", parents.Select(p => p.title))}", Wrap(EditorStyles.wordWrappedMiniLabel));
            }

            int totalSubtasks = 0;
            int completedSubtasks = 0;
            var seenChildIds = new HashSet<string>();
            if (card.checklistLinkedCardIds != null)
            {
                foreach (string childId in card.checklistLinkedCardIds)
                {
                    if (string.IsNullOrEmpty(childId) || !seenChildIds.Add(childId)) continue;
                    if (!_snapshotCardsById.TryGetValue(childId, out TaskCard childCard)) continue;
                    totalSubtasks++;
                    if (childCard.completed) completedSubtasks++;
                }
            }
            if (totalSubtasks > 0)
            {
                float completionPercent = (float)completedSubtasks / totalSubtasks * 100f;
                GUILayout.Label($"{TBStyles.ChildLinkIcon} Linked Subtasks: {completedSubtasks}/{totalSubtasks} completed ({completionPercent:0}%)", Wrap(EditorStyles.boldLabel));
            }
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(8);
            GUILayout.Label("Current Checklist Items & Linked Subtasks:", Wrap(EditorStyles.boldLabel));

            if (card.checklistItems == null || card.checklistItems.Count == 0)
            {
                GUILayout.Label("No checklist items yet.", Wrap(EditorStyles.wordWrappedMiniLabel));
            }
            else
            {
                for (int i = 0; i < card.checklistItems.Count; i++)
                {
                    bool stackChecklistActions = ContentWidth < 480f;
                    EditorGUILayout.BeginVertical();
                    EditorGUILayout.BeginHorizontal();
                    bool state = i < card.checklistStates.Count && card.checklistStates[i];
                    bool newState = TBStyles.DrawThemedCheckbox(state, "Mark this checklist item as completed or pending.", GUILayout.Width(20));
                    if (newState != state)
                    {
                        ATMNextService.SetChecklistItemState(card.id, i, newState);
                        InvalidateCardSnapshot();
                    }

                    string itemText = card.checklistItems[i] ?? "";
                    string linkedSubId = (card.checklistLinkedCardIds != null && i < card.checklistLinkedCardIds.Count) ? card.checklistLinkedCardIds[i] : null;

                    if (!string.IsNullOrEmpty(linkedSubId))
                    {
                        string subTitle = _snapshotCardsById.TryGetValue(linkedSubId, out TaskCard subCard) ? subCard.title : "Linked Card";
                        GUILayout.Label($"{TBStyles.ChildLinkIcon} {itemText} [Card: {subTitle}]", Wrap(EditorStyles.boldLabel), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true));
                    }
                    else
                    {
                        GUILayout.Label(itemText, Wrap(EditorStyles.wordWrappedLabel), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true));
                    }

                    bool actionTaken = !stackChecklistActions && DrawChecklistItemActions(card.id, i, linkedSubId, itemText, card.category, card.priority);
                    EditorGUILayout.EndHorizontal();
                    if (stackChecklistActions)
                    {
                        EditorGUILayout.BeginHorizontal();
                        GUILayout.FlexibleSpace();
                        actionTaken = DrawChecklistItemActions(card.id, i, linkedSubId, itemText, card.category, card.priority);
                        EditorGUILayout.EndHorizontal();
                    }
                    EditorGUILayout.EndVertical();
                    if (actionTaken)
                    {
                        InvalidateCardSnapshot();
                        break;
                    }
                }
            }

            EditorGUILayout.Space(8);
            BeginFieldRow(new GUIContent("Quick Checklist Item", "Type a short description for a new checklist item."));
            _newSubtaskText = TBStyles.DrawThemedTextField(_newSubtaskText, GUILayout.MinWidth(0f));
            if (ThemedTooltip.Button(new GUIContent("Add", "Add a new item to the task's checklist."), WrapButton(), GUILayout.Width(50), GUILayout.MinHeight(24f)) && !string.IsNullOrWhiteSpace(_newSubtaskText))
            {
                ATMNextService.AddChecklistItem(card.id, _newSubtaskText.Trim());
                InvalidateCardSnapshot();
                _newSubtaskText = "";
                GUI.FocusControl(null);
            }
            EndFieldRow();

            EditorGUILayout.Space(12);
            EditorGUILayout.BeginVertical(TBStyles.CardBox);
            GUILayout.Label($"{TBStyles.NewCardIcon} Create & Link Dedicated Child Subtask Card", Wrap(EditorStyles.boldLabel));
            EditorGUILayout.HelpBox("Creates a full child card on the board and links it into this card's checklist. This keeps your board organized without creating huge overwhelming flat lists.", MessageType.None);
            BeginFieldRow(new GUIContent("Subtask Title", "Enter the title for the new child card."));
            _newSubtaskText = TBStyles.DrawThemedTextField(_newSubtaskText, GUILayout.MinWidth(0f));
            EndFieldRow();

            BeginFieldRow(new GUIContent("Description", "Briefly describe what needs to be done in this subtask."));
            _newSubtaskCardDesc = TBStyles.DrawThemedTextField(_newSubtaskCardDesc, GUILayout.MinWidth(0f));
            EndFieldRow();
            BeginFieldRow(new GUIContent("Category", "Subtasks usually inherit the parent's category, but you can override it here."));
            _newSubtaskCardCategory = TBStyles.DrawThemedTextField(_newSubtaskCardCategory, GUILayout.MinWidth(0f));
            EndFieldRow();
            _newSubtaskCardPriority = DrawPrioritySlider(new GUIContent("Priority"), _newSubtaskCardPriority, "Set the priority for this subtask.");

            if (ThemedTooltip.Button(new GUIContent($"{TBStyles.ChildLinkIcon} Create & Link Child Subtask", "Create a new dedicated task card and automatically link it to this parent card."), WrapButton(), GUILayout.MinHeight(26f), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
            {
                if (!string.IsNullOrWhiteSpace(_newSubtaskText))
                {
                    var createdSubtask = ATMNextService.CreateSubtask(
                        card.id,
                        _newSubtaskText.Trim(),
                        _newSubtaskCardDesc,
                        category: _newSubtaskCardCategory,
                        priority: _newSubtaskCardPriority
                    );
                    if (createdSubtask != null)
                    {
                        InvalidateCardSnapshot();
                        _newSubtaskText = "";
                        _newSubtaskCardDesc = "";
                        GUI.FocusControl(null);
                        ShowNotification(new GUIContent("Child subtask card created & linked!"));
                    }
                }
            }
            EditorGUILayout.EndVertical();

            bool stackSubtaskPrompts = !RowFits(TBStyles.StandardButton, $"{TBStyles.ChecklistIcon} Copy Subtask Checklist Prompt", $"{TBStyles.ParentLinkIcon} Copy Epic & Subtasks Prompt");
            BeginAdaptiveRow(stackSubtaskPrompts);
            if (ThemedTooltip.Button(new GUIContent($"{TBStyles.ChecklistIcon} Copy Subtask Checklist Prompt", "Copy a prompt template to help an AI generate a detailed checklist for this specific task."), WrapButton(), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
            {
                string prompt = ATMNextPromptTemplates.SubtaskBreakdownPrompt
                    .Replace("{TITLE}", card.title)
                    .Replace("{DESCRIPTION}", card.description ?? "")
                    .Replace("{CATEGORY}", card.category ?? "");

                GUIUtility.systemCopyBuffer = prompt;
                ShowNotification(new GUIContent("Subtask prompt copied to clipboard!"));
            }

            if (ThemedTooltip.Button(new GUIContent($"{TBStyles.ParentLinkIcon} Copy Epic & Subtasks Prompt", "Copy a prompt template to help an AI break down this task into a full hierarchical Epic with child subtasks."), WrapButton(), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
            {
                string prompt = ATMNextPromptTemplates.EpicToSubtasksPrompt
                    .Replace("{INPUT}", $"{card.title}\n{card.description}");

                GUIUtility.systemCopyBuffer = prompt;
                ShowNotification(new GUIContent("Epic hierarchy prompt copied to clipboard!"));
            }
            EndAdaptiveRow(stackSubtaskPrompts);
            
            EditorGUILayout.Space(10);
            GUILayout.Label("🌿 AI Checklist Importer", Wrap(EditorStyles.boldLabel));
            EditorGUILayout.HelpBox("Paste a list of checklist items from an AI (one per line) to bulk-add them to this card.", MessageType.None);
            
            using (var scope = new EditorGUILayout.VerticalScope())
            {
                if (Event.current.type == EventType.Repaint)
                {
                    var borderColor = EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, 0.25f) : new Color(0f, 0f, 0f, 0.3f);
                    TBStyles.DrawGlassPanel(scope.rect, TBStyles.DropdownBg, borderColor, false);
                }
                
                GUILayout.Space(2);
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(2);
                _aiChecklistInput = DrawScrollableTextArea("ATMNextAiChecklist", _aiChecklistInput, 60f);
                GUILayout.Space(2);
                EditorGUILayout.EndHorizontal();
                GUILayout.Space(2);
            }

         
            
            if (ThemedTooltip.Button(new GUIContent($"{TBStyles.ChecklistIcon} Add AI Items to Checklist", "Parse the pasted text and add each line as a new checklist item."), WrapButton(), GUILayout.MinHeight(28f), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
            {
                if (!string.IsNullOrWhiteSpace(_aiChecklistInput))
                {
                    var items = _aiChecklistInput
                        .Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(s => s.Trim().TrimStart('-', '*', '[', ']', ' '))
                        .Where(s => !string.IsNullOrEmpty(s))
                        .ToList();

                    foreach (var item in items)
                    {
                        ATMNextService.AddChecklistItem(card.id, item);
                    }
                    if (items.Count > 0) InvalidateCardSnapshot();
                    _aiChecklistInput = "";
                    ShowNotification(new GUIContent($"Added {items.Count} items to checklist!"));
                }
            }

            EditorGUILayout.Space(10);
          
        }

        private bool DrawChecklistItemActions(string cardId, int itemIndex, string linkedSubId, string itemText, string category, int priority)
        {
            if (!string.IsNullOrEmpty(linkedSubId))
            {
                if (ThemedTooltip.Button(new GUIContent("Unlink", "Remove the link between this checklist item and its subtask card."), TBStyles.StandardButton, GUILayout.Width(52)))
                {
                    ATMNextService.UnlinkChildTask(cardId, linkedSubId);
                    return true;
                }
            }
            else if (ThemedTooltip.Button(new GUIContent($"{TBStyles.UrlIcon} Convert to Card", "Convert this checklist item into a dedicated task card on the board and link it as a subtask."), TBStyles.StandardButton, GUILayout.Width(115)))
            {
                ATMNextService.CreateSubtask(cardId, itemText, category: category, priority: priority);
                return true;
            }

            if (ThemedTooltip.Button(new GUIContent(TBStyles.CancelIcon, "Permanently remove this item from the checklist."), TBStyles.DeleteIconButton, GUILayout.Width(22)))
            {
                ATMNextService.RemoveChecklistItem(cardId, itemIndex);
                return true;
            }

            return false;
        }

        private void DrawDevlogWriterTab()
        {
            GUILayout.Label("📝 Devlog & AI Summary Writer", Wrap(EditorStyles.boldLabel));
            EditorGUILayout.HelpBox("💡 AI Chat Tip: You can ask your AI Assistant directly in chat to summarize your sprint, compile completed tasks into release notes, or create formatted devlog notes automatically!\n\nThis Devlog tab and its prompt templates are provided here in case you want to manually draft, format, or review devlogs with the help of AI.", MessageType.Info);
            BeginFieldRow(new GUIContent("Devlog Title", "The title of your new devlog or architecture note."));
            _devlogTitle = TBStyles.DrawThemedTextField(_devlogTitle, GUILayout.MinWidth(0f));
            EndFieldRow();

            BeginFieldRow(new GUIContent("Note Folder", "Optional folder name to organize your notes."));
            _devlogFolderName = TBStyles.DrawThemedTextField(_devlogFolderName, GUILayout.MinWidth(0f));
            EndFieldRow();

            BeginFieldRow(new GUIContent("Tags (comma-separated)", "Add descriptive tags to help filter and find this note later."));
            _devlogTags = TBStyles.DrawThemedTextField(_devlogTags, GUILayout.MinWidth(0f));
            EndFieldRow();

            ThemedTooltip.Label(new GUIContent("Markdown Content:", "Write your developer log or release notes here using Markdown."), Wrap(EditorStyles.wordWrappedMiniLabel));
            using (var scope = new EditorGUILayout.VerticalScope())
            {
                if (Event.current.type == EventType.Repaint)
                {
                    var borderColor = EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, 0.25f) : new Color(0f, 0f, 0f, 0.3f);
                    TBStyles.DrawGlassPanel(scope.rect, TBStyles.DropdownBg, borderColor, false);
                }
                
                GUILayout.Space(2);
                EditorGUILayout.BeginHorizontal();
                GUILayout.Space(2);
                _devlogContent = DrawScrollableTextArea("ATMNextDevlogContent", _devlogContent, 160f);
                GUILayout.Space(2);
                EditorGUILayout.EndHorizontal();
                GUILayout.Space(2);
            }

            bool stackDevlogButtons = !RowFits(TBStyles.StandardButton,
                $"{TBStyles.NotesTabIcon} Auto-Generate Draft",
                $"{TBStyles.NewCardIcon} Create Quick Note",
                $"{TBStyles.PriorityFilterIcon} Copy Sprint Summary Prompt");
            BeginAdaptiveRow(stackDevlogButtons);
            if (ThemedTooltip.Button(new GUIContent($"{TBStyles.NotesTabIcon} Auto-Generate Draft", "Scan all 'Done' tasks and generate a Markdown draft of release notes."), WrapButton(), GUILayout.MinHeight(28f), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
            {
                var doneCards = ATMNextService.GetCards().Where(c => c.completed).ToList();
                var inProgress = ATMNextService.GetCards().Where(c => !c.completed).ToList();
                
                var sb = new System.Text.StringBuilder();
                sb.AppendLine($"# 🚀 Devlog Update: {_devlogTitle}");
                sb.AppendLine();
                sb.AppendLine("## ✨ Completed Features & Improvements");
                if (doneCards.Count == 0) sb.AppendLine("- No tasks completed yet.");
                foreach (var c in doneCards) sb.AppendLine($"- **{c.title}** ({c.category})");
                
                sb.AppendLine();
                sb.AppendLine("## 🛠 In Progress & Next Steps");
                if (inProgress.Count == 0) sb.AppendLine("- All tasks completed!");
                foreach (var c in inProgress.Take(5)) sb.AppendLine($"- {c.title}");
                
                _devlogContent = sb.ToString();
                ShowNotification(new GUIContent("Draft generated!"));
            }

            if (ThemedTooltip.Button(new GUIContent($"{TBStyles.NewCardIcon} Create Quick Note", "Save your devlog or release notes as a Markdown Quick Note in the project."), WrapButton(), GUILayout.MinHeight(28f), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
            {
                if (!string.IsNullOrWhiteSpace(_devlogTitle))
                {
                    var tags = _devlogTags.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries).Select(t => t.Trim()).ToList();
                    var note = ATMNextService.CreateNote(_devlogTitle, _devlogContent, _devlogFolderName, tags);
                    if (note != null)
                    {
                        ShowNotification(new GUIContent($"Created Note '{note.title}'!"));
                    }
                }
            }

            if (ThemedTooltip.Button(new GUIContent($"{TBStyles.PriorityFilterIcon} Copy Sprint Summary Prompt", "Generate and copy a prompt that helps an AI write a sprint summary based on your current task status."), WrapButton(), GUILayout.MinHeight(28f), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
            {
                var cards = ATMNextService.GetCards().Select(c => $"- [{c.category}] {c.title}: {(c.completed ? "DONE" : "IN_PROGRESS")}").ToList();
                string prompt = ATMNextPromptTemplates.SprintSummaryPrompt
                    .Replace("{TITLE}", _devlogTitle)
                    .Replace("{TASKS}", string.Join("\n", cards.ToArray()));

                GUIUtility.systemCopyBuffer = prompt;
                ShowNotification(new GUIContent("Sprint Summary prompt copied!"));
            }
            EndAdaptiveRow(stackDevlogButtons);
        }

        private void DrawSprintHealthTab()
        {
            RefreshCardSnapshotIfNeeded();
            GUILayout.Label("📈 Sprint Health & Analytics", Wrap(EditorStyles.boldLabel));
            EditorGUILayout.HelpBox("Monitor your sprint's health with completion percentages, board-wide statistics, and category distributions.", MessageType.Info);
            var data = _data;
            var allCards = _snapshotCards;

            int total = allCards.Count;
            int done = allCards.Count(c => c.completed);
            int pending = total - done;
            float progress = total > 0 ? (float)done / total : 0f;

            EditorGUILayout.BeginVertical(TBStyles.CardBox);
            GUILayout.Label($"{TBStyles.PriorityFilterIcon} Sprint Progress", Wrap(EditorStyles.boldLabel));
            var progressRect = EditorGUILayout.GetControlRect(false, 20);
            string progressLabel = NarrowLayout
                ? $"{done}/{total} ({Mathf.RoundToInt(progress * 100)}%)"
                : $"{done} / {total} Tasks ({Mathf.RoundToInt(progress * 100)}%)";
            EditorGUI.ProgressBar(progressRect, progress, progressLabel);
            ThemedTooltip.SetTooltip(progressRect, $"Overall completion across all boards: {done} tasks done out of {total} total.");
            EditorGUILayout.EndVertical();

            EditorGUILayout.Space(8);
            GUILayout.Label("Board Statistics:", Wrap(EditorStyles.boldLabel));
            DrawStatRow("Total Boards:", data.boards.Count.ToString(), $"Total number of Kanban boards: {data.boards.Count}");
            DrawStatRow("Total Task Cards:", total.ToString(), $"Total number of task cards across all boards: {total}");
            DrawStatRow("Completed Cards:", done.ToString(), $"Number of cards marked as completed: {done}");
            DrawStatRow("Pending Tasks:", pending.ToString(), $"Number of cards still to be done: {pending}");
            DrawStatRow("Quick Notes:", (data.notes?.Count ?? 0).ToString(), $"Total number of Quick Notes: {data.notes?.Count ?? 0}");
            DrawStatRow("Note Folders:", (data.noteFolders?.Count ?? 0).ToString(), $"Total number of note folders: {data.noteFolders?.Count ?? 0}");

            EditorGUILayout.Space(10);
            GUILayout.Label("Categories Breakdown:", Wrap(EditorStyles.boldLabel));
            foreach (var cat in data.categories)
            {
                int count = allCards.Count(c => string.Equals(c.category, cat, StringComparison.OrdinalIgnoreCase));
                if (count > 0)
                {
                    DrawStatRow($"• {cat}:", $"{count} cards", $"{cat}: {count} cards in this category.");
                }
            }
        }

        private void DrawAgentFileButton(string relativeFilePath)
        {
            string displayName = relativeFilePath.Replace('\\', '/');
            if (ThemedTooltip.Button(new GUIContent($"Update {System.IO.Path.GetFileName(relativeFilePath)}", $"Update {displayName} in project root"), WrapButton(), GUILayout.MinHeight(24f), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
            {
                var result = ATMNextAgentProfile.UpdateAgentFile(relativeFilePath);
                string message = result == ATMNextAgentProfile.AgentFileUpdateResult.Updated ? $"{displayName} updated!"
                    : result == ATMNextAgentProfile.AgentFileUpdateResult.Failed ? $"Failed to update {displayName}. See Console."
                    : $"{displayName} up to date.";
                ShowNotification(new GUIContent(message));
            }
        }

        private void DrawAgentSetupTab()
        {
            GUILayout.Label("🤖 AI Agent & MCP Integration", Wrap(EditorStyles.boldLabel));
            EditorGUILayout.HelpBox("Configure Junie Pro, Cursor, Claude Code, or Unity AI Assistant to automatically consult, update, and manage your Kanban boards and notes.", MessageType.Info);

            EditorGUILayout.Space(8);
            using (new EditorGUILayout.VerticalScope(TBStyles.CardBox))
            {
                GUILayout.Label("🔌 Unity CLI & MCP Integration (Recommended)", Wrap(EditorStyles.boldLabel));
                EditorGUILayout.HelpBox("Unity now recommends using the Unity CLI for MCP integration. It is free and does not require an AI tools subscription.\n" +
                                        "Use the documentation link below for setup instructions.", MessageType.None);
                if (ThemedTooltip.Button(new GUIContent("Open Unity CLI documentation", "Open Unity's Unity CLI and MCP integration documentation."), WrapButton(), GUILayout.MinHeight(24f), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
                {
                    Application.OpenURL("https://docs.unity.com/en-us/unity-cli/replace-mcp-server-unity-cli");
                }
                
                EditorGUILayout.Space(2);
                GUILayout.Label("1. Prerequisites (Unity 6+)", Wrap(EditorStyles.miniBoldLabel));
                EditorGUILayout.HelpBox("• Unity 6 (6000.0) LTS or later, with the Editor open.", MessageType.None);

                EditorGUILayout.Space(2);
                GUILayout.Label("2. Setup & Configure (run in the project folder)", Wrap(EditorStyles.miniBoldLabel));
                EditorGUILayout.HelpBox("• Install pipeline: unity pipeline install\n  Check it with: unity status\n" +
                                        "• Configure client: unity mcp configure <client>\n  e.g. claude, cursor, vscode, windsurf (list all: unity mcp configure --list)\n" +
                                        "• (Optional) Install skills: unity skill install <agent-name>", MessageType.None);

                EditorGUILayout.Space(2);
                GUILayout.Label("3. Start Chatting", Wrap(EditorStyles.miniBoldLabel));
                EditorGUILayout.HelpBox("Once configured, simply ask your AI agent to manage your tasks or notes, and it will use the available 'atm_' MCP tools automatically.", MessageType.None);
            }

            EditorGUILayout.Space(8);
            using (new EditorGUILayout.VerticalScope(TBStyles.CardBox))
            {
                GUILayout.Label("🌉 External AI Bridge", Wrap(EditorStyles.boldLabel));
                EditorGUILayout.HelpBox("If your AI (Junie, Cursor, Rider) cannot call MCP tools directly, it can use the file-based bridge:\n\n" +
                                        "1. AI writes to: ProjectSettings / AwesomeTaskManager / external_command.json\n" +
                                        "2. Unity processes it and writes to: external_result.json\n\n" +
                                        "This bridge is active as long as this Unity Editor is open.", MessageType.None);
            }

            EditorGUILayout.Space(8);
            const string updateAllLabel = "Update All AI Instruction Files (AGENTS, CLAUDE, Cursor, Windsurf, Copilot)";
            string displayedUpdateAllLabel = RowFits(TBStyles.StandardButton, $"{TBStyles.NotesTabIcon} {updateAllLabel}")
                ? $"{TBStyles.NotesTabIcon} {updateAllLabel}"
                : "Update All AI Instruction Files";
            if (ThemedTooltip.Button(new GUIContent(displayedUpdateAllLabel, "Generates and updates AGENTS.md, CLAUDE.md, .cursorrules, .windsurfrules, and .github/copilot-instructions.md in the project root."), WrapButton(), GUILayout.MinHeight(30f), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
            {
                int count = ATMNextAgentProfile.EnsureAllAgentFilesUpdated(out int failedCount);
                int total = ATMNextAgentProfile.AgentFilePaths.Length;
                string message = failedCount > 0
                    ? $"Updated {count}, failed {failedCount} AI instruction file(s). See Console."
                    : count > 0
                        ? $"Updated {count} AI instruction file(s)! ({total - count} already up to date)"
                        : $"All {total} AI instruction files are already up to date.";
                ShowNotification(new GUIContent(message));
            }

            bool stackAgentFileRows = !RowFits(TBStyles.StandardButton, "Update AGENTS.md", "Update CLAUDE.md", "Update .cursorrules");
            BeginAdaptiveRow(stackAgentFileRows);
            {
                DrawAgentFileButton("AGENTS.md");
                DrawAgentFileButton("CLAUDE.md");
                DrawAgentFileButton(".cursorrules");
            }
            EndAdaptiveRow(stackAgentFileRows);

            bool stackMoreAgentFileRows = !RowFits(TBStyles.StandardButton, "Update .windsurfrules", "Update copilot-instructions.md");
            BeginAdaptiveRow(stackMoreAgentFileRows);
            {
                DrawAgentFileButton(".windsurfrules");
                DrawAgentFileButton(System.IO.Path.Combine(".github", "copilot-instructions.md"));
            }
            EndAdaptiveRow(stackMoreAgentFileRows);

            if (ThemedTooltip.Button(new GUIContent($"{TBStyles.BoardTabIcon} Copy Agent Guidelines to Clipboard", "Copy the full AI integration guidelines to your clipboard for use in external LLM tools."), WrapButton(), GUILayout.MinHeight(26f), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true)))
            {
                GUIUtility.systemCopyBuffer = ATMNextAgentProfile.AgentGuideline;
                ShowNotification(new GUIContent("Agent guidelines copied!"));
            }

            EditorGUILayout.Space(12);
            GUILayout.Label($"Available Tools ({_availableToolCatalog.Sum(c => c.Tools.Length)} MCP & Bridge Endpoints):", Wrap(EditorStyles.boldLabel));
            EditorGUILayout.Space(4);

            using (new EditorGUILayout.HorizontalScope())
            {
                ThemedTooltip.Label("🔍", "Filter available tools by name or description", null, GUILayout.Width(18), GUILayout.Height(20));
                _toolSearchQuery = TBStyles.DrawThemedTextField(_toolSearchQuery, TBStyles.ThemedSearchField, GUILayout.Height(20), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true));
                if (!string.IsNullOrEmpty(_toolSearchQuery))
                {
                    if (ThemedTooltip.Button("✕", "Clear search filter", TBStyles.ToolbarButton, GUILayout.Width(22), GUILayout.Height(20)))
                    {
                        _toolSearchQuery = "";
                        GUI.FocusControl(null);
                    }
                }
            }

            EditorGUILayout.Space(6);

            bool narrowToolList = ContentWidth < 480f;
            if (!narrowToolList)
            {
                EditorGUIUtility.labelWidth = Mathf.Min(240f, Mathf.Max(EditorGUIUtility.labelWidth, ContentWidth * 0.45f));
            }
            _agentSetupScroll = EditorGUILayout.BeginScrollView(_agentSetupScroll, false, false, GUIStyle.none, GUI.skin.verticalScrollbar, GUI.skin.scrollView, GUILayout.Height(240));

            int totalMatches = 0;
            string query = (_toolSearchQuery ?? "").Trim();
            bool hasFilter = !string.IsNullOrEmpty(query);
            bool renderedAnyCategory = false;

            for (int i = 0; i < _availableToolCatalog.Length; i++)
            {
                var cat = _availableToolCatalog[i];
                var matchingTools = hasFilter
                    ? cat.Tools.Where(t => t.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                                           t.Description.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0).ToArray()
                    : cat.Tools;

                if (matchingTools.Length > 0)
                {
                    totalMatches += matchingTools.Length;
                    if (renderedAnyCategory) EditorGUILayout.Space(4);
                    renderedAnyCategory = true;

                    GUILayout.Label($"{cat.CategoryName} ({matchingTools.Length})", Wrap(EditorStyles.miniBoldLabel));

                    foreach (var tool in matchingTools)
                    {
                        if (narrowToolList)
                        {
                            GUILayout.Label($"• {tool.Name}", Wrap(EditorStyles.boldLabel), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true));
                            GUILayout.Label(tool.Description, Wrap(EditorStyles.wordWrappedMiniLabel), GUILayout.MinWidth(0f), GUILayout.ExpandWidth(true));
                        }
                        else
                        {
                            ThemedTooltip.LabelField($"• {tool.Name}", tool.Description, tool.Description);
                        }
                    }
                }
            }

            if (hasFilter && totalMatches == 0)
            {
                EditorGUILayout.HelpBox($"No tools found matching \"{query}\".", MessageType.Info);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawFooter()
        {
            using (var scope = new EditorGUILayout.HorizontalScope(GUILayout.Height(24)))
            {
                if (Event.current.type == EventType.Repaint)
                {
                    TBStyles.DrawGlassPanel(scope.rect, TBStyles.TopBarBg, EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, 0.05f) : new Color(1f, 1f, 1f, 0.2f), false);
                }

                string fullTitle = " Awesome Task Manager Next – AI Edition";
                string buttonLabel = "Open Main Task Board";
                float titleAndButtonWidth = EditorStyles.miniLabel.CalcSize(new GUIContent(fullTitle)).x +
                                            EditorStyles.miniLabel.margin.horizontal +
                                            TBStyles.ToolbarButton.CalcSize(new GUIContent(buttonLabel)).x +
                                            TBStyles.ToolbarButton.margin.horizontal + 8f;
                GUILayout.Label(ContentWidth > titleAndButtonWidth ? fullTitle : " ATM Next", EditorStyles.miniLabel, GUILayout.MinWidth(0f));
                GUILayout.FlexibleSpace();
                if (ThemedTooltip.Button(new GUIContent(buttonLabel, "Open the standard Awesome Task Manager Kanban board window."), TBStyles.ToolbarButton, GUILayout.MinWidth(0f)))
                {
                    TaskBoardWindow.Open();
                }
                GUILayout.Space(4);
            }
        }
    }
}
