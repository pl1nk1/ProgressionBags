using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
using ProgressionBags.Items;

namespace ProgressionBags.Common
{
	// The draggable panel showing an open bag's slot grid.
	public class BagStorageUI : UIState
	{
		private const float SlotSize = 44f;
		private const float Padding = 8f;

		private static readonly Color ButtonColor = new(63, 82, 151);
		private static readonly Color ButtonHoverColor = new(96, 120, 200);

		// Shared UI tint for the panel and the item slots so they match
		public static readonly Color UIColor = new Color(63, 82, 151) * 0.85f;

		public StorageBag OpenBag { get; private set; }

		private UIPanel panel;
		private UIText titleText;
		private UISearchBar nameField;
		private UITextPanel<string> autoStackButton;
		private bool dragging;
		private Vector2 dragOffset;

		// Elements that should not initiate a window drag when clicked
		private readonly List<UIElement> noDrag = new();

		private string DisplayName =>
			string.IsNullOrEmpty(OpenBag?.CustomName) ? OpenBag?.Item.Name ?? "" : OpenBag.CustomName;

		public void SetBag(StorageBag bag)
		{
			OpenBag = bag;
			noDrag.Clear();
			RemoveAllChildren();

			int columns = bag.Columns;
			int rows = (bag.Capacity + columns - 1) / columns;

			panel = new UIPanel();
			panel.SetPadding(Padding);
			float gridWidth = columns * SlotSize;
			float gridHeight = rows * SlotSize;
			float panelHeight = gridHeight + Padding * 2 + 28f + 44f; // title + button row
			panel.Width.Set(gridWidth + Padding * 2, 0f);
			panel.Height.Set(panelHeight, 0f);
			panel.Left.Set(Main.screenWidth / 2f - (gridWidth + Padding * 2) / 2f, 0f);
			panel.Top.Set(Main.screenHeight / 2f - panelHeight / 2f, 0f);
			panel.BackgroundColor = UIColor;
			Append(panel);

			// Compact name label - only clicking this starts a rename, so the
			// rest of the title bar stays free for dragging the window.
			titleText = new UIText(DisplayName, 0.9f)
			{
				Top = { Pixels = 6f },
				Left = { Pixels = 4f }
			};
			titleText.OnLeftClick += (_, _) => BeginRename();
			panel.Append(titleText);
			noDrag.Add(titleText);

			// Text input field, shown only while editing the name
			nameField = new UISearchBar(LocalizedText.Empty, 0.9f)
			{
				Width = { Pixels = gridWidth - 120f },
				Height = { Pixels = 26f },
				Top = { Pixels = -2f },
				Left = { Pixels = 0f }
			};
			nameField.OnContentsChanged += text =>
			{
				if (OpenBag != null)
					OpenBag.CustomName = text ?? "";
			};
			noDrag.Add(nameField);

			UITextPanel<string> close = CreateButton("X", 0.8f, () => ModContent.GetInstance<BagUISystem>().Close());
			close.Width.Set(24f, 0f);
			close.HAlign = 1f;
			close.Top.Set(-6f, 0f); // sit higher so it clears the top slot row
			panel.Append(close);

			for (int i = 0; i < bag.Capacity; i++)
			{
				BagSlot slot = new(bag, i);
				slot.Left.Set(i % columns * SlotSize, 0f);
				slot.Top.Set(i / columns * SlotSize + 28f, 0f);
				panel.Append(slot);
				noDrag.Add(slot);
			}

			float buttonTop = 28f + rows * SlotSize + 8f;

			UITextPanel<string> sort = CreateButton("Sort", 0.75f, () => OpenBag?.Sort());
			sort.Top.Set(buttonTop, 0f);
			panel.Append(sort);

			autoStackButton = CreateButton(AutoStackLabel, 0.75f, ToggleAutoStack);
			autoStackButton.Top.Set(buttonTop, 0f);
			autoStackButton.HAlign = 0.5f;
			panel.Append(autoStackButton);

			UITextPanel<string> quickStack = CreateButton("Quick Stack", 0.75f, () => OpenBag?.QuickStackFrom(Main.LocalPlayer));
			quickStack.Top.Set(buttonTop, 0f);
			quickStack.HAlign = 1f;
			panel.Append(quickStack);
		}

		private string AutoStackLabel => OpenBag != null && OpenBag.AutoStack ? "Auto: On" : "Auto: Off";

		// Toggles automatically pulling matching items into the bag over time
		// (handled by BagShiftClickPlayer), not just on manual Quick Stack clicks
		private void ToggleAutoStack()
		{
			if (OpenBag == null)
				return;

			OpenBag.AutoStack = !OpenBag.AutoStack;
			autoStackButton.SetText(AutoStackLabel);
		}

		// A button with a hover highlight, hover tick, and a click sound
		private UITextPanel<string> CreateButton(string text, float scale, Action onClick)
		{
			UITextPanel<string> button = new(text, scale)
			{
				Height = { Pixels = 24f },
				BackgroundColor = ButtonColor
			};
			button.OnMouseOver += (_, _) =>
			{
				SoundEngine.PlaySound(SoundID.MenuTick);
				button.BackgroundColor = ButtonHoverColor;
				button.BorderColor = Color.White;
			};
			button.OnMouseOut += (_, _) =>
			{
				button.BackgroundColor = ButtonColor;
				button.BorderColor = Color.Black;
			};
			button.OnLeftClick += (_, _) =>
			{
				SoundEngine.PlaySound(SoundID.Grab);
				onClick();
			};
			noDrag.Add(button);
			return button;
		}

		// Clicking the name label swaps in the input field and focuses it
		private void BeginRename()
		{
			if (OpenBag == null || nameField.Parent != null)
				return;

			titleText.Remove();
			nameField.SetContents(OpenBag.CustomName ?? "");
			panel.Append(nameField);
			if (!nameField.IsWritingText)
				nameField.ToggleTakingText();
		}

		private void EndRename()
		{
			if (nameField.Parent == null)
				return;

			if (nameField.IsWritingText)
				nameField.ToggleTakingText();
			nameField.Remove();
			titleText.SetText(DisplayName);
			if (titleText.Parent == null)
				panel.Append(titleText);
		}

		public override void Update(GameTime gameTime)
		{
			base.Update(gameTime);
			if (panel == null)
				return;

			// Finish renaming immediately on Enter, Escape, click-away, or if the
			// field otherwise stopped taking input
			if (nameField.Parent != null)
			{
				bool submitted = Main.keyState.IsKeyDown(Keys.Enter) || Main.keyState.IsKeyDown(Keys.Escape);
				bool clickedAway = Main.mouseLeftRelease && !nameField.ContainsPoint(Main.MouseScreen);
				if (submitted || clickedAway || !nameField.IsWritingText)
				{
					EndRename();

					// The click that dismisses the editor should only dismiss it,
					// not also pick up an item from the slot underneath
					if (clickedAway)
						Main.mouseLeftRelease = false;
				}
			}

			if (panel.ContainsPoint(Main.MouseScreen) || (nameField?.IsWritingText ?? false))
				Main.LocalPlayer.mouseInterface = true;

			if (dragging)
			{
				panel.Left.Set(Main.mouseX - dragOffset.X, 0f);
				panel.Top.Set(Main.mouseY - dragOffset.Y, 0f);
				Recalculate();
			}
		}

		public override void LeftMouseDown(UIMouseEvent evt)
		{
			base.LeftMouseDown(evt);
			if (panel == null || !panel.ContainsPoint(evt.MousePosition))
				return;

			// Drag from anywhere on the panel except an interactive element
			foreach (UIElement element in noDrag)
			{
				if (element.ContainsPoint(evt.MousePosition))
					return;
			}

			dragging = true;
			dragOffset = new Vector2(Main.mouseX - panel.Left.Pixels, Main.mouseY - panel.Top.Pixels);
		}

		public override void LeftMouseUp(UIMouseEvent evt)
		{
			base.LeftMouseUp(evt);
			dragging = false;
		}
	}
}
