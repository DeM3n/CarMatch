using UnityEngine;

namespace CarMatch.Gameplay
{
    public static class ProceduralSpriteLibrary
    {
        private static Sprite _roundedRect;
        private static Sprite _borderFrame;
        private static Sprite _crate;
        private static Sprite[] _wallVariants;
        private static Sprite _arrowUp;
        private static Sprite _circle;
        private static Font _defaultFont;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticCache()
        {
            _roundedRect = null;
            _borderFrame = null;
            _crate = null;
            _wallVariants = null;
            _arrowUp = null;
            _circle = null;
            _defaultFont = null;
        }

        public static Sprite RoundedRect
        {
            get
            {
                if (!IsAlive(_roundedRect))
                {
                    _roundedRect = CreateRoundedRectSprite(64, 14);
                }
                return _roundedRect;
            }
        }

        public static Sprite BorderFrame
        {
            get
            {
                if (!IsAlive(_borderFrame))
                {
                    _borderFrame = CreateBorderFrameSprite(64, 14, 5);
                }
                return _borderFrame;
            }
        }

        public static Sprite Crate
        {
            get
            {
                if (!IsAlive(_crate))
                {
                    _crate = CreateCrateSprite(64);
                }
                return _crate;
            }
        }

        public static Sprite Wall => GetConnectedWallSprite(0);

        /// <summary>
        /// Bitmask: 1=Up, 2=Down, 4=Left, 8=Right. Connected edges omit borders and corner rounding so adjacent walls fuse seamlessly.
        /// </summary>
        public static Sprite GetConnectedWallSprite(int connectMask)
        {
            connectMask &= 15;
            if (_wallVariants == null || _wallVariants.Length != 16)
            {
                _wallVariants = new Sprite[16];
            }

            if (!IsAlive(_wallVariants[connectMask]))
            {
                _wallVariants[connectMask] = CreateWallSprite(64, connectMask);
            }

            return _wallVariants[connectMask];
        }

        public static Sprite ArrowUp
        {
            get
            {
                if (!IsAlive(_arrowUp))
                {
                    _arrowUp = CreateArrowUpSprite(64);
                }
                return _arrowUp;
            }
        }

        public static Sprite Circle
        {
            get
            {
                if (!IsAlive(_circle))
                {
                    _circle = CreateCircleSprite(64);
                }
                return _circle;
            }
        }

        public static Font DefaultFont
        {
            get
            {
                if (_defaultFont == null)
                {
                    _defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (_defaultFont == null)
                    {
                        _defaultFont = Font.CreateDynamicFontFromOSFont("Arial", 24);
                    }
                }
                return _defaultFont;
            }
        }

        private static bool IsAlive(Sprite sprite)
        {
            return sprite != null && sprite.texture != null;
        }

        private static Sprite CreateRoundedRectSprite(int size, int radius)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float alpha = RoundedRectAlpha(x, y, size, size, radius);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            var sprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Sprite CreateBorderFrameSprite(int size, int radius, int thickness)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color[] pixels = new Color[size * size];
            int innerSize = size - thickness * 2;
            int innerRadius = Mathf.Max(2, radius - thickness);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float outer = RoundedRectAlpha(x, y, size, size, radius);
                    float inner = 0f;
                    int ix = x - thickness;
                    int iy = y - thickness;
                    if (ix >= 0 && ix < innerSize && iy >= 0 && iy < innerSize)
                    {
                        inner = RoundedRectAlpha(ix, iy, innerSize, innerSize, innerRadius);
                    }

                    float alpha = Mathf.Clamp01(outer - inner);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            var sprite = Sprite.Create(
                tex,
                new Rect(0, 0, size, size),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect,
                new Vector4(radius, radius, radius, radius));
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Sprite CreateCrateSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color baseWood = new Color(0.86f, 0.66f, 0.42f, 1f);
            Color darkWood = new Color(0.56f, 0.38f, 0.20f, 1f);
            Color lightWood = new Color(0.95f, 0.78f, 0.54f, 1f);

            Color[] pixels = new Color[size * size];
            int border = 7;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float mask = RoundedRectAlpha(x, y, size, size, 8);
                    if (mask <= 0.01f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    bool isBorder = x < border || x >= size - border || y < border || y >= size - border;
                    bool isDiag1 = Mathf.Abs(x - y) < 5;
                    bool isDiag2 = Mathf.Abs((x + y) - (size - 1)) < 5;

                    Color col = baseWood;
                    if (isBorder)
                    {
                        col = darkWood;
                    }
                    else if (isDiag1 || isDiag2)
                    {
                        col = lightWood;
                    }

                    col.a = mask;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Sprite CreateWallSprite(int size, int connectMask)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            bool connUp = (connectMask & 1) != 0;
            bool connDown = (connectMask & 2) != 0;
            bool connLeft = (connectMask & 4) != 0;
            bool connRight = (connectMask & 8) != 0;

            Color mainCol = new Color(0.30f, 0.36f, 0.46f, 1f);
            Color stripeCol = new Color(0.22f, 0.27f, 0.36f, 1f);
            Color borderCol = new Color(0.18f, 0.22f, 0.30f, 1f);

            const int radius = 8;
            const int border = 4;
            Color[] pixels = new Color[size * size];

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // Note: Texture y=0 is bottom, y=size-1 is top
                    float mask = ConnectedCornerAlpha(x, y, size, radius, connUp, connDown, connLeft, connRight);
                    if (mask <= 0.01f)
                    {
                        pixels[y * size + x] = Color.clear;
                        continue;
                    }

                    bool isBorder = (!connLeft && x < border)
                        || (!connRight && x >= size - border)
                        || (!connDown && y < border)
                        || (!connUp && y >= size - border);

                    bool isStripe = ((x + y) / 8) % 2 == 0;
                    Color col = isBorder ? borderCol : (isStripe ? stripeCol : mainCol);
                    col.a = mask;
                    pixels[y * size + x] = col;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static float ConnectedCornerAlpha(
            int x,
            int y,
            int size,
            int radius,
            bool connUp,
            bool connDown,
            bool connLeft,
            bool connRight)
        {
            float px = x + 0.5f;
            float py = y + 0.5f;

            // Round a corner only when both edges meeting at that corner are exposed (not connected)
            if (!connLeft && !connDown && px < radius && py < radius)
            {
                return CornerCircleAlpha(px, py, radius, radius, radius);
            }
            if (!connRight && !connDown && px > size - radius && py < radius)
            {
                return CornerCircleAlpha(px, py, size - radius, radius, radius);
            }
            if (!connLeft && !connUp && px < radius && py > size - radius)
            {
                return CornerCircleAlpha(px, py, radius, size - radius, radius);
            }
            if (!connRight && !connUp && px > size - radius && py > size - radius)
            {
                return CornerCircleAlpha(px, py, size - radius, size - radius, radius);
            }

            return 1f;
        }

        private static float CornerCircleAlpha(float px, float py, float cx, float cy, float radius)
        {
            float dx = px - cx;
            float dy = py - cy;
            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            return Mathf.Clamp01(radius - dist + 0.5f);
        }

        private static Sprite CreateArrowUpSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color[] pixels = new Color[size * size];
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float nx = (x - half) / half;
                    float ny = (y - half) / half;

                    bool inHead = ny >= -0.05f && ny <= 0.75f && Mathf.Abs(nx) <= (0.75f - ny) * 0.9f;
                    bool inShaft = ny >= -0.70f && ny < 0.05f && Mathf.Abs(nx) <= 0.24f;

                    pixels[y * size + x] = (inHead || inShaft) ? Color.white : Color.clear;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static Sprite CreateCircleSprite(int size)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave
            };

            Color[] pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;
            float radius = size * 0.46f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                    float alpha = Mathf.Clamp01(radius - dist + 0.5f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            sprite.hideFlags = HideFlags.HideAndDontSave;
            return sprite;
        }

        private static float RoundedRectAlpha(int x, int y, int width, int height, int radius)
        {
            float px = x + 0.5f;
            float py = y + 0.5f;

            float cx = Mathf.Clamp(px, radius, width - radius);
            float cy = Mathf.Clamp(py, radius, height - radius);

            float dx = px - cx;
            float dy = py - cy;
            float dist = Mathf.Sqrt(dx * dx + dy * dy);
            return Mathf.Clamp01(radius - dist + 0.5f);
        }
    }
}
