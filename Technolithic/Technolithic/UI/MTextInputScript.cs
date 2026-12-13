using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace Technolithic
{
    public class MTextInputScript : MScript
    {
        private const float UNDERSCORE_TIME = .5f;
        private const float REPEAT_DELAY = .5f;
        private const float REPEAT_EVERY = 1 / 30f;

        private string currentText = "";
        public string CurrentText 
        { 
            get { return currentText; }
            set
            {
                currentText = value;

                text.Text = currentText;
                underscoreText.X = text.TextWidth + 4;

                OnCurrentTextChanges?.Invoke(currentText);
            }
        }
        private bool underscore;
        private float underscoreCounter;
        private float repeatCounter = 0;
        private Keys? repeatKey = null;

        private MyText text;
        private MyText underscoreText;

        public TextInputRules Rules { get; } = new TextInputRules { CanRender = RenderManager.HasTextGlyph };

        public int CharactersLimit { get => Rules.CharactersLimit; set => Rules.CharactersLimit = value; }
        public bool AllowIllegalSigns { get => Rules.AllowIllegalSigns; set => Rules.AllowIllegalSigns = value; }

        // The on-screen keyboard covers the field, so it shows what the text is for
        public string Caption { get; set; } = "";

        public Action<string> OnCurrentTextChanges { get; set; }

        public MTextInputScript() : base(true)
        {

        }

        public void ResetText()
        {
            CurrentText = "";
            underscoreText.X = 8;
            underscoreText.Y = 6;
            text.Text = "";
        }

        public override void Awake()
        {
        }

        public override void Begin()
        {
            text = new MyText(ParentNode.Scene);
            text.Text = "";
            text.X = 8;
            text.Y = 6;
            ParentNode.AddChildNode(text);

            underscoreText = new MyText(ParentNode.Scene);
            underscoreText.Text = "|";
            underscoreText.X = 8;
            underscoreText.Y = 6;
            ParentNode.AddChildNode(underscoreText);
        }

        public override void Update(int mouseX, int mouseY)
        {
            underscoreCounter += Engine.DeltaTime;
            while (underscoreCounter >= UNDERSCORE_TIME)
            {
                underscoreCounter -= UNDERSCORE_TIME;
                underscore = !underscore;
            }

            underscoreText.Active = underscore;

            if (MInput.Mouse.PressedLeftButton && ParentNode.Intersects(mouseX, mouseY))
                ShowOnScreenKeyboard();

            KeyboardState currentState = MInput.Keyboard.CurrentState;
            bool shift = currentState.IsKeyDown(Keys.LeftShift) || currentState.IsKeyDown(Keys.RightShift);

            if (repeatKey.HasValue)
            {
                if (currentState.IsKeyDown(repeatKey.Value))
                {
                    underscoreText.Active = true;
                    repeatCounter += Engine.DeltaTime;

                    while (repeatCounter >= REPEAT_DELAY)
                    {
                        HandleKey(repeatKey.Value, shift);
                        repeatCounter -= REPEAT_EVERY;
                    }
                }
                else
                {
                    repeatKey = null;
                    repeatCounter = 0;
                }
            }

            foreach (Keys key in currentState.GetPressedKeys())
            {
                if (MInput.Keyboard.PreviousState.IsKeyUp(key))
                {
                    HandleKey(key, shift);
                    break;
                }
            }
        }

        private void ShowOnScreenKeyboard()
        {
            IOnScreenKeyboard keyboard = PlatformServices.OnScreenKeyboard;

            if (keyboard.IsAvailable)
                keyboard.Show(Caption, CurrentText, CharactersLimit, enteredText => CurrentText = Rules.Apply(enteredText));
        }

        private void HandleKey(Keys key, bool shift)
        {
            switch (key)
            {
                case Keys.Back:
                    repeatKey = Keys.Back;
                    if (CurrentText.Length > 0)
                        CurrentText = CurrentText.Substring(0, CurrentText.Length - 1);
                    break;
                case Keys.Delete:
                    CurrentText = "";
                    break;
                default:
                    if (key == Keys.Space)
                        repeatKey = Keys.Space;

                    if (KeyCharacters.TryGet(key, shift, out char character) && Rules.CanAppend(CurrentText, character))
                        CurrentText += character;
                    break;
            }
        }

        public override void Render()
        {
            base.Render();
        }
    }
}
