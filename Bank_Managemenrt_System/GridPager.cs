using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Bank_Managemenrt_System
{
    public sealed class GridPager
    {
        private readonly DataGridView _grid;
        private readonly Label _emptyLabel;
        private readonly Label _pageInfo;
        private readonly Button _prev;
        private readonly Button _next;
        private readonly Panel _bar;
        private Action<int, int> _renderRows;
        private List<int> _indices = new List<int>();
        private string _searchTerm;
        private int _currentPage = 1;

        public int PageSize { get; set; } = 15;
        public Panel Bar => _bar;
        public IReadOnlyList<int> CurrentIndices => _indices;

        public GridPager(DataGridView grid, Panel gridBody, Action<int, int> renderRows, int pageSize = 15)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
            _renderRows = renderRows ?? throw new ArgumentNullException(nameof(renderRows));
            PageSize = pageSize;
            _emptyLabel = ListSearchHelper.CreateEmptyOverlay(gridBody);

            _bar = new Panel { Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(0, 8, 0, 0) };
            _pageInfo = new Label
            {
                AutoSize = true,
                Font = UiHelper.BodyFont(9F),
                ForeColor = Theme.TextMuted,
                Location = new Point(0, 10),
                Text = "Showing 0 to 0 of 0 entries"
            };
            _prev = new Button
            {
                Text = "◀",
                Size = new Size(32, 28),
                FlatStyle = FlatStyle.Flat,
                Font = UiHelper.BodyFont(9F),
                Cursor = Cursors.Hand
            };
            _next = new Button
            {
                Text = "▶",
                Size = new Size(32, 28),
                FlatStyle = FlatStyle.Flat,
                Font = UiHelper.BodyFont(9F),
                Cursor = Cursors.Hand
            };
            _prev.FlatAppearance.BorderColor = Theme.Border;
            _next.FlatAppearance.BorderColor = Theme.Border;
            _prev.Click += (s, e) => { if (_currentPage > 1) { _currentPage--; Render(); } };
            _next.Click += (s, e) =>
            {
                int maxPage = Math.Max(1, (int)Math.Ceiling(_indices.Count / (double)PageSize));
                if (_currentPage < maxPage) { _currentPage++; Render(); }
            };

            _bar.Controls.Add(_next);
            _bar.Controls.Add(_prev);
            _bar.Controls.Add(_pageInfo);
            _bar.Resize += (s, e) =>
            {
                _next.Location = new Point(_bar.Width - 36, 6);
                _prev.Location = new Point(_next.Left - 40, 6);
            };
        }

        public void SetRenderCallback(Action<int, int> renderRows)
        {
            _renderRows = renderRows;
        }

        public void SetItems(IList<int> indices, string searchTerm)
        {
            _indices = indices != null ? new List<int>(indices) : new List<int>();
            _searchTerm = searchTerm;
            _currentPage = 1;
            Render();
        }

        public void Render()
        {
            _grid.Rows.Clear();
            _grid.ColumnHeadersVisible = false;

            if (_indices.Count == 0)
            {
                _pageInfo.Text = "Showing 0 to 0 of 0 entries";
                _prev.Enabled = false;
                _next.Enabled = false;
                ListSearchHelper.ApplyResult(_grid, _emptyLabel, 0, _searchTerm);
                _grid.ClearSelection();
                return;
            }

            int maxPage = Math.Max(1, (int)Math.Ceiling(_indices.Count / (double)PageSize));
            if (_currentPage > maxPage) _currentPage = maxPage;
            if (_currentPage < 1) _currentPage = 1;

            int start = (_currentPage - 1) * PageSize;
            int end = Math.Min(start + PageSize, _indices.Count);
            _renderRows?.Invoke(start, end);

            _pageInfo.Text = $"Showing {start + 1} to {end} of {_indices.Count} entries";
            _prev.Enabled = _currentPage > 1;
            _next.Enabled = _currentPage < maxPage;

            ListSearchHelper.ApplyResult(_grid, _emptyLabel, _indices.Count, _searchTerm);
            _grid.ClearSelection();
            _grid.Refresh();
        }
    }
}
