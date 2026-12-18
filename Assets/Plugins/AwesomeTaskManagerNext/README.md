# 🤖 Awesome Task Manager Next – AI Kanban & Notes

**The intelligent AI companion and automation extension for Awesome Task Manager in Unity.**

Seamlessly bridge your Unity game development workflow with **Junie Pro**, **Claude Code**, **Cursor**, **Windsurf**, **Rider AI**, and **Unity AI Assistant**.

## 💡 The Core Philosophy: 100% Chat-Driven AI Workflow

> **⚡ 100% Feature Parity in Chat**: While Awesome Task Manager Next provides dedicated in-editor tabs for manual tasks, **ALL features (creating boards, task generation, bulk GDD imports, subtask breakdowns, checklist synchronization, note management, sprint health analytics, and devlogs) can and should be done directly through natural language chat with your AI assistant!**

Instead of manually typing tasks or clicking buttons, simply tell your AI assistant what you need:
- *"Read our Game Design Document and create our combat milestone tasks in Awesome Task Manager."*
- *"Break down the Ball Physics task into linked child subtasks and checklists."*
- *"I just finished testing the Strike feedback, move the card to Done and check off its items."*
- *"Summarize everything we completed in this sprint and save it as a Devlog note."*

The in-editor **AI Assistant Window** (`Tools → Awesome Task Manager Next (AI)`) and its prompt templates are provided as a visual fallback in case you want to manually create tasks, review hierarchies, or copy prompt templates with the help of AI.

---

## 🚀 Quick Start Guide

1. **Prerequisite**: Ensure **Awesome Task Manager** is installed in your project.
   No MCP setup or terminal access is required for task management; the file command bridge below works directly with project files while Unity is open.
2. **Open Assistant**: In the Unity top menu, open **`Tools → Awesome Task Manager Next (AI)`**.
3. **Configure Agent Guidelines**: Switch to the **⚙ Setup** tab and click **"Update AGENTS.md"** to inject ATM Next instructions into your AI agent's profile.
4. **Chat with your AI**: Open your IDE AI chat (Junie, Cursor, Claude, Rider) and ask it to inspect your boards or generate tasks!

---

## 💬 Natural Language Chat Examples

Here are everyday prompts you can give to your AI coding assistant:

### 1. GDD & Backlog Import
> *"Here is the design for our new Inventory System. Please create an Epic task card with detailed subtasks in the '📋 To Do' column on our active board."*

### 2. Implementation & Checklist Tracking
> *"Before we implement the Pin Damage logic, check our ATM board. As we write and test the code, check off the completed checklist items and move the card to '🔨 In Progress'."*

### 3. Sprint Summary & Devlogs
> *"Generate a formatted Markdown devlog of all tasks completed today, group them by category, and save it in our Quick Notes under the 'Devlogs' folder."*

---

## 🧩 In-Editor Assistant Tabs

Access these via `Tools → Awesome Task Manager Next (AI)`:

| Tab | Purpose & Workflow |
|---|---|
| **👋 Intro** | High-level overview, workflow recommendations, and 1-click jump to Setup. |
| **🤖 Generator** | High-speed importer for pasting structured JSON or copying prompt templates to mass-create tasks. |
| **🌿 Subtasks** | Visual parent-child hierarchy manager to link cards, break down Epics, or convert checklist items into cards. |
| **📝 Devlog** | 1-click Markdown release notes generator that compiles completed tasks into formatted notes. |
| **📊 Health** | Real-time sprint dashboard showing completion percentages, category distribution, and overdue items. |
| **⚙ Setup** | MCP tool inspector, prompt guideline manager, and `AGENTS.md` synchronization. |

---

## 🛠 Model Context Protocol (MCP) & AI Bridge

### 🛡 AI Guardrails & Efficiency
To ensure cost-effective and efficient integration, AI agents should follow these guardrails:
- **Selective Testing**: Agents are discouraged from running or creating tests unless strictly necessary for verification of high-risk logic. Agents should never run tests, compile, enter Play Mode, or refresh assets to verify task, card, note, or board operations; the returned bridge result is the verification, and test runs reload the scene/domain and freeze the Editor.
- **Token Efficiency**: Agents should minimize tool calls and file reads, grouping operations (like `atm_bulk_create_tasks`, `atm_bulk_update_tasks`, `atm_bulk_move_tasks`, `atm_bulk_clone_tasks`, and `atm_bulk_delete_tasks`) to conserve tokens.
- **Minimalist Edits**: Apply the smallest possible changes to achieve the goal, avoiding unsolicited refactors.

### 🌉 External AI Bridge (Junie, Rider, File-only agents)
If your environment cannot directly call MCP tools, use the file command bridge while Unity is open. It works on any operating system and does not require terminal, PowerShell, Python, or `jq` access.

#### Command file (no terminal needed)
Generate a unique `requestId`, write one command or one sequential batch to `ProjectSettings/AwesomeTaskManager/external_command.json` (writing it replaces the previous contents), then read `external_result.json` until its `requestId` matches. Unity truncates the command file after consumption and writes the result; empty, whitespace-only, and `{}` command files are treated as idle. Do not clear or delete an old result before sending the command. Put related actions for the same request into one batch; later commands can refer to earlier items by title. Batches are limited to 100 commands, and are not atomic, so successful earlier commands are not rolled back if a later command fails. Execution continues after failures by default; set `stopOnError` to `true` to skip the remaining commands after the first failure.
```json
{
  "requestId": "unique-id-for-this-request",
  "commands": [
    { "tool": "atm_create_note", "parameters": { "Title": "Physics Note", "Content": "Notes about physics." } },
    { "tool": "atm_create_task", "parameters": { "Title": "Physics Follow-up", "Description": "Review the note." } },
    { "tool": "atm_link_item", "parameters": { "CardIdOrTitle": "Physics Follow-up", "LinkType": "note", "Target": "Physics Note" } }
  ]
}
```
Accept a result only when its `requestId` matches the value you sent; otherwise re-read it rather than treating an old result as current. Batch responses include an overall `success` and `executed` / `failed` counts, with each command's result in `results`. Trust the returned batch result; do not send a follow-up verification search unless the user asks for one. Re-read after about 0.5–1 second, then check about once per second until the matching result appears or the 30-second timeout is reached. If no result arrives, stop and tell the user Unity may be closed, compiling, or busy. Do not clear or delete the queued command or edit any other ATM data files. After the matching result has been read and the request is complete, clear `ProjectSettings/AwesomeTaskManager/external_result.json` by overwriting it with empty content (or `{}`) in one write; never delete it, and do not clear it before a matching result arrives or after a timeout. Do not check afterwards whether the result is empty or whether `external_command.json` still contains a command.

### 🌐 Unity CLI & MCP (Optional native-tools route)
If your agent supports native MCP tools, configure the Unity CLI integration and use the registered `atm_*` tools directly. Unity's CLI does not require an AI tools subscription. Installation and setup details are in the [Unity CLI documentation](https://docs.unity.com/en-us/unity-cli/replace-mcp-server-unity-cli).

1. **Prerequisites (Unity 6+)**: **Unity 6 (6000.0) LTS** or later, with the Editor open.
2. **Setup & Configure** (run in the project folder):
   - Install the pipeline: `unity pipeline install`, then check it with `unity status`.
   - Configure your client: `unity mcp configure <client>` (e.g. `claude`, `cursor`, `vscode`, `windsurf`; `unity mcp configure --list` shows all).
   - (Optional) Install skills: `unity skill install <agent-name>`
3. **Direct Commands**: Agents can use `unity command` to list and run available Unity Editor commands.
4. **Start Chatting**: Once configured, ask your AI agent to manage tasks or notes using the available `atm_*` MCP tools.

---

### ⚠️ Important AI Agent Directive
> **AI Agents & Assistants**: For routine task management, use registered `atm_*` tools or the terminal-free command-file bridge (`external_command.json` and the matching `external_result.json`). Use `atm_help` to discover exact parameters. Do not search ATM Next source or open/edit raw ATM data JSON to learn tool details or inspect task data. If a call fails, correct it from the error hint or `atm_help`; if Unity is unavailable, stop and tell the user. Source inspection is appropriate when the user explicitly asks you to change or debug ATM Next itself.

On editor load, ATM Next refreshes the managed section only in existing agent instruction files that already contain its marker. It creates or updates `.aiignore`, `.cursorignore`, `.codeiumignore`, and Claude deny rules only when you click **Update All AI Instruction Files** in Setup or run the bridge-only `atm_sync_agent_files` command. These are client-dependent best-effort guardrails; agents must still use the tools and never edit the data files directly.

### 📋 Available Tools List:

### 📋 Board & Column Management
- `atm_get_boards`: Retrieve all boards, columns, cards, checklist progress, and completion states.
- `atm_create_board`: Create a new task board.
- `atm_delete_board`: Remove a board and all its tasks (requires `confirm: true`).
- `atm_create_column`: Add a new column to a board.
- `atm_move_column`: Move a column to another board or reorder within a board.
- `atm_clone_column`: Clone/duplicate a column (with or without cards) to another board or within the same board.
- `atm_reorder_column`: Reorder columns left, right, first, last, or to a specific target index.
- `atm_delete_column`: Remove a column and all its task cards (requires `confirm: true`).
- `atm_set_active_board`: Switch the active task board in the Unity Editor.
- `atm_set_filter`: Set or reset UI board filters (category, assignee, priority, search text).
- `atm_get_filter`: Inspect active filter settings and matching card statistics.
- `atm_delete_all_tasks_in_column`: Clear all tasks in a column (requires `confirm: true`).
- `atm_move_all_tasks_between_boards`: Bulk move tasks between boards (requires `confirm: true`).

### 🃏 Task & Card Operations (Generator & Bulk)
- `atm_create_task`: Create a task card with category, priority, due date, assignees, and checklists.
- `atm_bulk_create_tasks`: Create dozens of task cards in bulk from an array of task objects (ideal for GDD backlog imports).
- `atm_update_task`: Update task title, description, category, priority, color label, assignees, or completion status.
- `atm_bulk_update_tasks`: Bulk update multiple cards' properties (category, color, priority, assignees, completion, archive status) in a single atomic batch operation.
- `atm_move_task`: Move a single card between columns or boards.
- `atm_bulk_move_tasks`: Move multiple cards at once to a target column/board in a single operation.
- `atm_clone_task`: Clone/duplicate a task card to another column or board.
- `atm_bulk_clone_tasks`: Clone/duplicate multiple task cards across columns or boards in a single atomic batch operation.
- `atm_reorder_task`: Reorder cards up/down within a column or set specific index position (matching card up/down arrows).
- `atm_delete_task`: Remove a task card (requires `confirm: true`).
- `atm_bulk_delete_tasks`: Delete multiple task cards across columns or boards in a single atomic batch operation (requires `confirm: true`).
- `atm_manage_checklist`: Add, toggle, or remove checklist items on a card.
- `atm_search`: Search across all task titles, descriptions, categories, checklists, assignees, notes, boards, columns, and ATM tools. Supports filtering by board, column, category, assignee, and scope.

### 🏷 Categories & Assignees Management
- `atm_create_category`: Create a new category tag and optionally assign its default color index.
- `atm_get_categories`: List all task categories and their color label indices.
- `atm_delete_category`: Delete a category globally and remove it from cards (requires `confirm: true`).
- `atm_create_assignee`: Create a new team member / assignee with custom avatar colors.
- `atm_get_assignees`: List all assignees with IDs and styling.
- `atm_delete_assignee`: Delete an assignee and unassign them from cards (requires `confirm: true`).

### 🌳 Hierarchical Subtasks & Epics (Breakdown)
- `atm_create_subtask`: Create a child task card linked to a parent card with bidirectional completion sync.
- `atm_convert_checklist_to_subtasks`: Convert all plain checklist items on a card into linked child subtask cards.
- `atm_link_subtask`: Link an existing card as a child to a parent task (with circular reference protection).
- `atm_unlink_subtask`: Remove the parent-child link between two cards.
- `atm_get_subtasks`: Query hierarchical parent/child relationships and subtask progress.
- `atm_create_epic_hierarchy`: Atomically create a parent Epic task and multiple linked subtasks.

### 📝 Quick Notes & Devlogs (Devlog Writer & Bulk Operations)
- `atm_get_notes`: List all Quick Notes and folders.
- `atm_create_note`: Create a Markdown note in a folder with custom tags and pinned status.
- `atm_bulk_create_notes`: Batch create multiple Markdown notes across folders in a single atomic operation.
- `atm_update_note`: Edit content, move folders, rename, or pin/unpin notes.
- `atm_bulk_update_notes`: Bulk edit multiple notes at once (update/append content, change folders, add/remove tags, set colors or pinned status).
- `atm_bulk_move_notes`: Move multiple Quick Notes to a target folder in a single atomic batch operation.
- `atm_delete_note`: Delete a Quick Note (requires `confirm: true`).
- `atm_bulk_delete_notes`: Delete multiple Quick Notes in bulk (requires `confirm: true`).
- `atm_generate_devlog`: Automatically compile completed ('Done') cards into a formatted Markdown devlog and save it as a Quick Note.
- `atm_link_item`: Link a note, external URL, or Unity project asset to a task card.
- `atm_bulk_link_items`: Link multiple notes, URLs, or project assets to one or multiple task cards simultaneously in a single atomic batch.

### 📊 Sprint Analytics & Health
- `atm_get_project_summary`: Get high-level sprint metrics, completion rates, category stats, and overdue counts.
- `atm_help`: List registered bridge tools or inspect one tool's parameter names, types, and defaults.

---

## 💻 Programmatic C# API (`ATMNextService`)

You can also automate ATM Next directly in your own editor scripts:

```csharp
using AwesomeTaskManager.Next;
using System.Collections.Generic;

// 1. Create an Epic and linked child subtasks
var parent = ATMNextService.CreateCard("Active Board", "📋 To Do", "Epic: Weapon Upgrade System", category: "Gameplay", priority: 3);
var subtaskA = ATMNextService.CreateSubtask(parent.id, "Weapon Stats ScriptableObject Schema", category: "Architecture");
var subtaskB = ATMNextService.CreateSubtask(parent.id, "Upgrade UI Window & Material Costs", category: "UI");

// 2. Complete a subtask (automatically checks parent checklist)
ATMNextService.SetCardCompletion(subtaskA.id, true);

// 3. Bulk update cards (e.g. assign team members and apply categories)
ATMNextService.BulkUpdateCards(
    new[] { new ATMNextService.BulkUpdateItem { cardIdOrTitle = parent.id } },
    defaultCategory: "Gameplay",
    defaultColorLabel: 2,
    defaultAssignees: new List<string> { "LeadDev" }
);

// 4. Batch create and manage Quick Notes
var (createdCount, _, _) = ATMNextService.BulkCreateNotes(new[]
{
    new ATMNextService.BulkCreateNoteItem { title = "Combat Balancing", content = "# Combat Design\n- Tuned attack cooldowns.", folderName = "Design" },
    new ATMNextService.BulkCreateNoteItem { title = "Sound FX List", content = "# Audio Assets\n- Sword swing\n- Hit impact", folderName = "Audio" }
});

// 5. Bulk move notes between folders
ATMNextService.BulkMoveNotes(new[]
{
    new ATMNextService.BulkMoveNoteItem { noteIdOrTitle = "Combat Balancing", targetFolderName = "GDD" }
});

// 6. Bulk link notes and assets to cards
ATMNextService.BulkLinkItems(new[]
{
    new ATMNextService.BulkLinkItemEntry { cardIdOrTitle = parent.id, target = "Combat Balancing", linkType = "note" },
    new ATMNextService.BulkLinkItemEntry { cardIdOrTitle = parent.id, target = "https://docs.unity.com", linkType = "url" }
});

// 7. Bulk delete tasks
ATMNextService.BulkDeleteCards(new[] { subtaskA.id, subtaskB.id });
```

## Changelog

### 1.0.2
- The AI Assistant tab bar now shows a horizontal scrollbar when its tabs overflow a narrow window.
- The AI Assistant's Generator, Subtasks, Devlog, Health, and Setup tabs now adapt to narrow docked windows with wrapped labels and buttons, stacked field controls, and compact statistics.
- The Subtasks and Health tabs reuse a card snapshot instead of repeatedly reloading project data during GUI redraws.
- Multiline text areas in the AI Assistant now show a vertical scrollbar when their content exceeds the fixed-height editor, follow the cursor, and wrap long text such as Bulk AI Importer JSON.

### 1.0.1
- Removed bundled terminal helper scripts and their automatic installation/process execution.
- Guard files are now updated only when requested from the Setup tab or through `atm_sync_agent_files`.
- **Upgrading from 1.0.0:** delete the `atm.ps1` and `atm.sh` files that 1.0.0 copied into your project root. They are no longer used or maintained; agents should use the file command bridge instead.
- The file command bridge now runs sequential `commands` batches in one round trip, with per-command results and optional `stopOnError`.
- Agent guidance now recommends batching related operations, trusting returned results instead of verifying with another search, and polling at short intervals.
- Bridge files remain in place: Unity clears consumed commands, and agents clear completed results by overwriting `external_result.json` with empty content instead of deleting either file.
- Agent guidance now forbids running tests, compiling, entering Play Mode, or `atm_refresh` to verify task and note operations, which avoids unnecessary scene/domain reloads.

---

## 🛡 Data Integrity & Safety

- **Zero Project Bloat**: Task and note data is stored cleanly in `ProjectSettings/AwesomeTaskManager/AwesomeTaskManager.json` (outside `Assets/`), keeping game builds lightweight and repository diffs clean.
- **Safety Confirmations**: Destructive operations (clearing columns, deleting boards) require explicit `confirm: true` parameter verification.
- **Live UI Synchronization**: Changes made by AI agents or C# scripts trigger instant editor repaints on all open board windows.
