using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace SliceVR.UI
{
    /// <summary>
    /// Bàn phím nhập hàm hoặc phương trình mặt phẳng chỉ bằng nhìn giữ, dựng lúc chạy trên bảng chọn hàm.
    /// Khi mở, bàn phím thay chỗ nội dung cũ của bảng; khi đóng, nội dung cũ hiện lại.
    /// </summary>
    public sealed class ExpressionKeypad
    {
        public delegate GazeButton ButtonFactory(string label, float x, float y, float width, Action click,
            string hint, GazeButton template, Transform parent);

        private const float KeyWidth = 80f;
        private const float ColumnStep = 88f;
        private const float RowStep = 62f;
        private const float FirstRowY = 134f;

        // Ký tự hiện trên phím cũng là ký tự thêm vào biểu thức.
        public static readonly string[][] FunctionKeys =
        {
            new[] { "x", "y", "(", ")", "^" },
            new[] { "7", "8", "9", "/", "sin(" },
            new[] { "4", "5", "6", "*", "cos(" },
            new[] { "1", "2", "3", "-", "sqrt(" },
            new[] { "0", ".", "pi", "+", "exp(" }
        };

        public static readonly string[][] PlaneKeys =
        {
            new[] { "x", "y", "z", "=", "-" },
            new[] { "7", "8", "9", "+", "0" },
            new[] { "4", "5", "6", ".", "/" },
            new[] { "1", "2", "3", "(", ")" }
        };

        private readonly ExpressionInput _input = new ExpressionInput();
        private readonly string _prefix;
        private readonly Transform _panel;
        private readonly GameObject _root;
        private readonly TMP_Text _expression;
        private readonly TMP_Text _message;
        private readonly Func<string, string> _submit;
        private readonly List<GameObject> _covered = new List<GameObject>();

        /// <param name="prefix">Phần hiện trước biểu thức, ví dụ "z = ".</param>
        /// <param name="submit">Vẽ biểu thức; trả về lỗi tiếng Việt, hoặc null nếu thành công.</param>
        public ExpressionKeypad(Transform panel, GazeButton keyTemplate, TMP_Text textTemplate,
            ButtonFactory addButton, string[][] rows, string prefix, string submitLabel, string submitHint,
            Func<string, string> submit)
        {
            _prefix = prefix;
            _panel = panel;
            _submit = submit;
            _root = new GameObject("ExpressionKeypad", typeof(RectTransform));
            _root.transform.SetParent(panel, false);

            _expression = AddText(textTemplate, 270f, 56f, 28f);
            _message = AddText(textTemplate, 205f, 66f, 17f);

            for (var row = 0; row < rows.Length; row++)
            {
                for (var column = 0; column < rows[row].Length; column++)
                {
                    var key = rows[row][column];
                    addButton(key, (column - 2) * ColumnStep, FirstRowY - row * RowStep, KeyWidth,
                        () => Append(key), "Thêm " + key + " vào biểu thức.", keyTemplate, _root.transform);
                }
            }

            var editY = FirstRowY - rows.Length * RowStep;
            addButton("Xóa", -110f, editY, 212f, () => Edit(_input.Backspace),
                "Xóa phần vừa nhập.", keyTemplate, _root.transform);
            addButton("Xóa hết", 110f, editY, 212f, () => Edit(_input.Clear),
                "Xóa toàn bộ biểu thức.", keyTemplate, _root.transform);
            addButton("Đóng", -110f, editY - RowStep, 212f, Close,
                "Đóng bàn phím.", keyTemplate, _root.transform);
            addButton(submitLabel, 110f, editY - RowStep, 212f, Submit,
                submitHint, keyTemplate, _root.transform);
            _root.SetActive(false);
        }

        public void Open()
        {
            if (_root.activeSelf) return;
            foreach (Transform child in _panel)
            {
                if (child.gameObject.activeSelf) _covered.Add(child.gameObject);
            }
            foreach (var item in _covered) item.SetActive(false);
            _root.SetActive(true);
            Refresh("Nhìn giữ từng phím để nhập. Muốn nhập lại cùng một phím, nhìn ra ngoài rồi nhìn lại.");
        }

        private void Close()
        {
            _root.SetActive(false);
            foreach (var item in _covered) item.SetActive(true);
            _covered.Clear();
        }

        private void Append(string key) =>
            Refresh(_input.Append(key) ? string.Empty : "Biểu thức đã đạt độ dài tối đa.");

        private void Edit(Action edit)
        {
            edit();
            Refresh(string.Empty);
        }

        private void Submit()
        {
            var error = _submit(_input.Text);
            if (error == null) Close();
            else Refresh(error);
        }

        private void Refresh(string message)
        {
            _expression.text = _prefix + _input.Text + "_";
            _message.text = message;
        }

        private TMP_Text AddText(TMP_Text template, float y, float height, float fontSize)
        {
            var text = UnityEngine.Object.Instantiate(template, _root.transform);
            var rect = (RectTransform)text.transform;
            rect.anchoredPosition = new Vector2(0f, y);
            rect.sizeDelta = new Vector2(432f, height);
            // Biểu thức dài hoặc lỗi dài thì tự thu nhỏ chữ cho vừa khung.
            text.enableAutoSizing = true;
            text.fontSizeMin = 13f;
            text.fontSizeMax = fontSize;
            return text;
        }
    }
}
