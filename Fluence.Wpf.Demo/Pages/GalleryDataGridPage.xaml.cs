/*
 * Copyright 2026 Dan Cunningham
 *
 * Redistribution and use in source and binary forms, with or without
 * modification, are permitted provided that the following conditions are met:
 *
 * 1. Redistributions of source code must retain the above copyright notice,
 *    this list of conditions and the following disclaimer.
 * 2. Redistributions in binary form must reproduce the above copyright notice,
 *    this list of conditions and the following disclaimer in the documentation
 *    and/or other materials provided with the distribution.
 * 3. Neither the name of the copyright holder nor the names of its contributors
 *    may be used to endorse or promote products derived from this software
 *    without specific prior written permission.
 *
 * THIS SOFTWARE IS PROVIDED BY THE COPYRIGHT HOLDERS AND CONTRIBUTORS "AS IS"
 * AND ANY EXPRESS OR IMPLIED WARRANTIES, INCLUDING, BUT NOT LIMITED TO, THE
 * IMPLIED WARRANTIES OF MERCHANTABILITY AND FITNESS FOR A PARTICULAR PURPOSE
 * ARE DISCLAIMED. IN NO EVENT SHALL THE COPYRIGHT HOLDER OR CONTRIBUTORS BE
 * LIABLE FOR ANY DIRECT, INDIRECT, INCIDENTAL, SPECIAL, EXEMPLARY, OR
 * CONSEQUENTIAL DAMAGES (INCLUDING, BUT NOT LIMITED TO, PROCUREMENT OF
 * SUBSTITUTE GOODS OR SERVICES; LOSS OF USE, DATA, OR PROFITS; OR BUSINESS
 * INTERRUPTION) HOWEVER CAUSED AND ON ANY THEORY OF LIABILITY, WHETHER IN
 * CONTRACT, STRICT LIABILITY, OR TORT (INCLUDING NEGLIGENCE OR OTHERWISE)
 * ARISING IN ANY WAY OUT OF THE USE OF THIS SOFTWARE, EVEN IF ADVISED OF
 * THE POSSIBILITY OF SUCH DAMAGE.
 */

using System;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Threading;

namespace Fluence.Wpf.Demo.Pages
{
    internal sealed partial class GalleryDataGridPage : Page
    {
        // Below this card width, the rail leaves less than the editing grid's column floor.
        private const double EditingRailBreakWidth = 760;

        private static readonly string BasicXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.DataGrid.BasicDataGrid",
            "    <fluence:DataGrid\n" +
            "        x:Name=\"BasicGrid\"\n" +
            "        Height=\"320\"\n" +
            "        AutoGenerateColumns=\"False\"\n" +
            "        FrozenColumnCount=\"1\"\n" +
            "        IsReadOnly=\"True\">\n" +
            "        <fluence:DataGrid.Columns>\n" +
            "            <DataGridTextColumn Width=\"160\" Binding=\"{Binding Name}\" Header=\"Product\" />\n" +
            "            <DataGridTextColumn Width=\"140\" Binding=\"{Binding Category}\" Header=\"Category\" />\n" +
            "            <DataGridTextColumn Width=\"140\" Binding=\"{Binding Supplier}\" Header=\"Supplier\" />\n" +
            "            <DataGridTextColumn Width=\"100\" Binding=\"{Binding Quantity}\" Header=\"Quantity\" />\n" +
            "            <DataGridCheckBoxColumn Width=\"100\" Binding=\"{Binding InStock}\" Header=\"In stock\" />\n" +
            "        </fluence:DataGrid.Columns>\n" +
            "    </fluence:DataGrid>\n");

        private const string BasicCSharpSource = SampleModelUsings +
                                                 "\n" +
                                                 "namespace Fluence.Wpf.Demo.Pages.DataGrid\n" +
                                                 "{\n" +
                                                 "    public partial class BasicDataGrid : UserControl\n" +
                                                 "    {\n" +
                                                 "        public BasicDataGrid()\n" +
                                                 "        {\n" +
                                                 "            InitializeComponent();\n" +
                                                 "\n" +
                                                 "            BasicGrid.ItemsSource = DataGridSampleItem.CreateCatalog(1000);\n" +
                                                 "\n" +
                                                 "            // IsItemSelectable = false is the WinUI SelectionMode=\"None\" case.\n" +
                                                 "            BasicGrid.IsItemSelectable = true;\n" +
                                                 "            BasicGrid.GridLinesVisibility = DataGridGridLinesVisibility.Horizontal;\n" +
                                                 "        }\n" +
                                                 SampleRowSource +
                                                 "    }\n" +
                                                 "}\n";

        private static readonly string GroupedXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.DataGrid.GroupedDataGrid",
            "    <fluence:DataGrid\n" +
            "        x:Name=\"GroupedGrid\"\n" +
            "        Height=\"320\"\n" +
            "        AutoGenerateColumns=\"False\"\n" +
            "        IsReadOnly=\"True\">\n" +
            "        <fluence:DataGrid.Columns>\n" +
            "            <DataGridTextColumn Width=\"180\" Binding=\"{Binding Name}\" Header=\"Product\" />\n" +
            "            <DataGridTextColumn Width=\"140\" Binding=\"{Binding Supplier}\" Header=\"Supplier\" />\n" +
            "            <DataGridTextColumn Width=\"100\" Binding=\"{Binding Quantity}\" Header=\"Quantity\" />\n" +
            "        </fluence:DataGrid.Columns>\n" +
            "    </fluence:DataGrid>\n");

        private const string GroupedCSharpSource = SampleModelUsings +
                                                   "using System.Windows.Data;\n" +
                                                   "\n" +
                                                   "namespace Fluence.Wpf.Demo.Pages.DataGrid\n" +
                                                   "{\n" +
                                                   "    public partial class GroupedDataGrid : UserControl\n" +
                                                   "    {\n" +
                                                   "        private readonly ListCollectionView _view;\n" +
                                                   "\n" +
                                                   "        public GroupedDataGrid()\n" +
                                                   "        {\n" +
                                                   "            InitializeComponent();\n" +
                                                   "\n" +
                                                   "            _view = new ListCollectionView(DataGridSampleItem.CreateCatalog(40));\n" +
                                                   "            _view.GroupDescriptions.Add(new PropertyGroupDescription(nameof(DataGridSampleItem.Category)));\n" +
                                                   "            GroupedGrid.ItemsSource = _view;\n" +
                                                   "        }\n" +
                                                   "\n" +
                                                   "        // Call this as the user types in a filter box.\n" +
                                                   "        public void ApplyFilter(string filterText)\n" +
                                                   "        {\n" +
                                                   "            _view.Filter = filterText.Length is 0\n" +
                                                   "                ? null\n" +
                                                   "                : item => item is DataGridSampleItem product\n" +
                                                   "                    && CultureInfo.InvariantCulture.CompareInfo.IndexOf(product.Name, filterText, CompareOptions.IgnoreCase) >= 0;\n" +
                                                   "        }\n" +
                                                   "\n" +
                                                   "        public void ExpandAll()\n" +
                                                   "        {\n" +
                                                   "            GroupedGrid.ExpandAllGroups();\n" +
                                                   "        }\n" +
                                                   "\n" +
                                                   "        public void CollapseAll()\n" +
                                                   "        {\n" +
                                                   "            GroupedGrid.CollapseAllGroups();\n" +
                                                   "        }\n" +
                                                   SampleRowSource +
                                                   "    }\n" +
                                                   "}\n";

        private static readonly string EditableXamlSource = DemoSampleXaml.UserControl(
            "Fluence.Wpf.Demo.Pages.DataGrid.EditableDataGrid",
            "    <Grid>\n" +
            "    <Grid.ColumnDefinitions><ColumnDefinition Width=\"*\" /><ColumnDefinition Width=\"Auto\" /></Grid.ColumnDefinitions>\n" +
            "    <fluence:DataGrid\n" +
            "        x:Name=\"EditableGrid\"\n" +
            "        AutoGenerateColumns=\"False\"\n" +
            "        CanUserAddRows=\"False\"\n" +
            "        CellEditEnding=\"EditableGrid_CellEditEnding\"\n" +
            "        RowEditEnding=\"EditableGrid_RowEditEnding\">\n" +
            "        <fluence:DataGrid.EmptyContent>\n" +
            "            <TextBlock Text=\"No products.\" />\n" +
            "        </fluence:DataGrid.EmptyContent>\n" +
            "        <fluence:DataGrid.Columns>\n" +
            "            <DataGridTextColumn Width=\"*\" MinWidth=\"88\" Binding=\"{Binding Name}\" Header=\"Product\" />\n" +
            "            <DataGridTextColumn Width=\"90\" MinWidth=\"90\" Binding=\"{Binding Quantity}\" Header=\"Quantity\" />\n" +
            "            <DataGridCheckBoxColumn Width=\"84\" MinWidth=\"84\" Binding=\"{Binding InStock}\" Header=\"In stock\" />\n" +
            "            <DataGridTemplateColumn Width=\"Auto\" MinWidth=\"136\" Header=\"Rating\" SortMemberPath=\"Rating\">\n" +
            "                <DataGridTemplateColumn.CellTemplate>\n" +
            "                    <DataTemplate>\n" +
            "                        <fluence:RatingControl Value=\"{Binding Rating, Mode=TwoWay, UpdateSourceTrigger=PropertyChanged}\" />\n" +
            "                    </DataTemplate>\n" +
            "                </DataGridTemplateColumn.CellTemplate>\n" +
            "            </DataGridTemplateColumn>\n" +
            "            <DataGridTemplateColumn Width=\"100\" MinWidth=\"100\" Header=\"Fulfilment\" SortMemberPath=\"Progress\">\n" +
            "                <DataGridTemplateColumn.CellTemplate>\n" +
            "                    <DataTemplate>\n" +
            "                        <fluence:ProgressBar Maximum=\"100\" Value=\"{Binding Progress}\" />\n" +
            "                    </DataTemplate>\n" +
            "                </DataGridTemplateColumn.CellTemplate>\n" +
            "            </DataGridTemplateColumn>\n" +
            "        </fluence:DataGrid.Columns>\n" +
            "    </fluence:DataGrid>\n" +
            "    <StackPanel Grid.Column=\"1\" Margin=\"24,0,0,0\">\n" +
            "        <fluence:Button Content=\"Clear rows\" Click=\"ClearRows_Click\" />\n" +
            "        <fluence:Button Content=\"Restore rows\" Click=\"RestoreRows_Click\" />\n" +
            "        <TextBlock Text=\"Output:\" />\n" +
            "        <TextBlock x:Name=\"EditResultText\" Text=\"No edits yet.\" TextWrapping=\"Wrap\" />\n" +
            "    </StackPanel>\n" +
            "    </Grid>\n");

        private const string EditableCSharpSource = SampleModelUsings +
                                                    "using System.Linq;\n" +
                                                    "using System.Windows.Threading;\n" +
                                                    "\n" +
                                                    "namespace Fluence.Wpf.Demo.Pages.DataGrid\n" +
                                                    "{\n" +
                                                    "    public partial class EditableDataGrid : UserControl\n" +
                                                    "    {\n" +
                                                    "        private readonly ObservableCollection<DataGridSampleItem> _rows = DataGridSampleItem.CreateCatalog(8);\n" +
                                                    "        private string? _rowEditColumn;\n" +
                                                    "\n" +
                                                    "        public EditableDataGrid()\n" +
                                                    "        {\n" +
                                                    "            InitializeComponent();\n" +
                                                    "\n" +
                                                    "            // The row model reports validation errors to the grid.\n" +
                                                    "            EditableGrid.ItemsSource = _rows;\n" +
                                                    "            foreach (DataGridSampleItem row in _rows)\n" +
                                                    "            {\n" +
                                                    "                row.PropertyChanged += Row_PropertyChanged;\n" +
                                                    "            }\n" +
                                                    "        }\n" +
                                                    "\n" +
                                                    "        private void Row_PropertyChanged(object? sender, PropertyChangedEventArgs e)\n" +
                                                    "        {\n" +
                                                    "            if (string.Equals(e.PropertyName, nameof(DataGridSampleItem.Rating), StringComparison.Ordinal) && sender is DataGridSampleItem row)\n" +
                                                    "            {\n" +
                                                    "                EditResultText.Text = row.Name + \" rating: \" + row.Rating.ToString(CultureInfo.CurrentCulture);\n" +
                                                    "            }\n" +
                                                    "        }\n" +
                                                    "\n" +
                                                    "        private void EditableGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)\n" +
                                                    "        {\n" +
                                                    "            if (e.EditAction != DataGridEditAction.Commit)\n" +
                                                    "            {\n" +
                                                    "                EditResultText.Text = \"Edit cancelled.\";\n" +
                                                    "                return;\n" +
                                                    "            }\n" +
                                                    "\n" +
                                                    "            string column = e.Column.Header as string ?? string.Empty;\n" +
                                                    "            DataGridCell? cell = e.EditingElement.Parent as DataGridCell;\n" +
                                                    "            object row = e.Row.Item;\n" +
                                                    "            new DispatcherSynchronizationContext(Dispatcher, DispatcherPriority.Background).Post(_ => OnCellCommitSettled(cell, column, row), state: null);\n" +
                                                    "        }\n" +
                                                    "\n" +
                                                    "        private void EditableGrid_RowEditEnding(object sender, DataGridRowEditEndingEventArgs e)\n" +
                                                    "        {\n" +
                                                    "            if (e.EditAction == DataGridEditAction.Commit)\n" +
                                                    "            {\n" +
                                                    "                object row = e.Row.Item;\n" +
                                                    "                new DispatcherSynchronizationContext(Dispatcher, DispatcherPriority.Background).Post(_ => ReportEditResult(row), state: null);\n" +
                                                    "            }\n" +
                                                    "            else\n" +
                                                    "            {\n" +
                                                    "                _rowEditColumn = null;\n" +
                                                    "                EditResultText.Text = \"Edit cancelled.\";\n" +
                                                    "            }\n" +
                                                    "        }\n" +
                                                    "\n" +
                                                    "        private void OnCellCommitSettled(DataGridCell? cell, string column, object row)\n" +
                                                    "        {\n" +
                                                    "            if (cell?.IsEditing == true)\n" +
                                                    "            {\n" +
                                                    "                return;\n" +
                                                    "            }\n" +
                                                    "            _rowEditColumn ??= column;\n" +
                                                    "            ReportEditResult(row);\n" +
                                                    "        }\n" +
                                                    "\n" +
                                                    "        private void ReportEditResult(object row)\n" +
                                                    "        {\n" +
                                                    "            if (_rowEditColumn is not string column || row is not DataGridSampleItem item\n" +
                                                    "                || EditableGrid.ItemContainerGenerator.ContainerFromItem(item) is DataGridRow { IsEditing: true })\n" +
                                                    "            {\n" +
                                                    "                return;\n" +
                                                    "            }\n" +
                                                    "\n" +
                                                    "            _rowEditColumn = null;\n" +
                                                    "            string? error = item.GetErrors(nameof(DataGridSampleItem.Name)).Cast<string>()\n" +
                                                    "                .Concat(item.GetErrors(nameof(DataGridSampleItem.Quantity)).Cast<string>()).FirstOrDefault();\n" +
                                                    "            EditResultText.Text = error is null\n" +
                                                    "                ? \"Edited \" + column + \" on \" + item.Name + \".\"\n" +
                                                    "                : \"Validation error: \" + error;\n" +
                                                    "        }\n" +
                                                    "\n" +
                                                    "        private void ClearRows_Click(object sender, System.Windows.RoutedEventArgs e) => ClearRows();\n" +
                                                    "\n" +
                                                    "        private void RestoreRows_Click(object sender, System.Windows.RoutedEventArgs e)\n" +
                                                    "        {\n" +
                                                    "            foreach (DataGridSampleItem row in _rows)\n" +
                                                    "            {\n" +
                                                    "                row.PropertyChanged -= Row_PropertyChanged;\n" +
                                                    "            }\n" +
                                                    "            _rows.Clear();\n" +
                                                    "            foreach (DataGridSampleItem row in DataGridSampleItem.CreateCatalog(8))\n" +
                                                    "            {\n" +
                                                    "                row.PropertyChanged += Row_PropertyChanged;\n" +
                                                    "                _rows.Add(row);\n" +
                                                    "            }\n" +
                                                    "        }\n" +
                                                    "\n" +
                                                    "        // EmptyContent shows when the rows are cleared.\n" +
                                                    "        public void ClearRows()\n" +
                                                    "        {\n" +
                                                    "            foreach (DataGridSampleItem row in _rows)\n" +
                                                    "            {\n" +
                                                    "                row.PropertyChanged -= Row_PropertyChanged;\n" +
                                                    "            }\n" +
                                                    "            _rows.Clear();\n" +
                                                    "        }\n" +
                                                    SampleRowSource +
                                                    "    }\n" +
                                                    "}\n";

        private const string SampleModelUsings = "using System;\n" +
                                                 "using System.Collections;\n" +
                                                 "using System.Collections.ObjectModel;\n" +
                                                 "using System.ComponentModel;\n" +
                                                 "using System.Globalization;\n" +
                                                 "using System.Windows.Controls;\n";

        // The row is nested within each displayed UserControl so every copied pair stands alone.
        private const string SampleRowSource = "\n" +
                                               "        public sealed class DataGridSampleItem : INotifyDataErrorInfo, INotifyPropertyChanged\n" +
                                               "        {\n" +
                                               "            private static readonly string[] Categories = { \"Hardware\", \"Software\", \"Services\", \"Accessories\" };\n" +
                                               "            private static readonly string[] Suppliers = { \"Contoso\", \"Fabrikam\", \"Northwind\", \"Tailspin\", \"Wingtip\" };\n" +
                                               "            private string _name = string.Empty;\n" +
                                               "            private int _quantity;\n" +
                                               "            private double _rating;\n" +
                                               "\n" +
                                               "            public event EventHandler<DataErrorsChangedEventArgs>? ErrorsChanged;\n" +
                                               "            public event PropertyChangedEventHandler? PropertyChanged;\n" +
                                               "\n" +
                                               "            public string Name\n" +
                                               "            {\n" +
                                               "                get => _name;\n" +
                                               "                set\n" +
                                               "                {\n" +
                                               "                    _name = value;\n" +
                                               "                    ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Name)));\n" +
                                               "                }\n" +
                                               "            }\n" +
                                               "\n" +
                                               "            public int Quantity\n" +
                                               "            {\n" +
                                               "                get => _quantity;\n" +
                                               "                set\n" +
                                               "                {\n" +
                                               "                    _quantity = value;\n" +
                                               "                    ErrorsChanged?.Invoke(this, new DataErrorsChangedEventArgs(nameof(Quantity)));\n" +
                                               "                }\n" +
                                               "            }\n" +
                                               "\n" +
                                               "            public string Category { get; set; } = string.Empty;\n" +
                                               "            public string Supplier { get; set; } = string.Empty;\n" +
                                               "            public bool InStock { get; set; }\n" +
                                               "            public double Rating\n" +
                                               "            {\n" +
                                               "                get => _rating;\n" +
                                               "                set\n" +
                                               "                {\n" +
                                               "                    if (_rating == value) return;\n" +
                                               "                    _rating = value;\n" +
                                               "                    PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Rating)));\n" +
                                               "                }\n" +
                                               "            }\n" +
                                               "            public double Progress { get; set; }\n" +
                                               "            public bool HasErrors => string.IsNullOrWhiteSpace(Name) || Quantity < 0;\n" +
                                               "\n" +
                                               "            public IEnumerable GetErrors(string? propertyName)\n" +
                                               "            {\n" +
                                               "                if (propertyName == nameof(Name) && string.IsNullOrWhiteSpace(Name))\n" +
                                               "                {\n" +
                                               "                    yield return \"Enter a product name.\";\n" +
                                               "                }\n" +
                                               "\n" +
                                               "                if (propertyName == nameof(Quantity) && Quantity < 0)\n" +
                                               "                {\n" +
                                               "                    yield return \"Quantity cannot be negative.\";\n" +
                                               "                }\n" +
                                               "            }\n" +
                                               "\n" +
                                               "            public static ObservableCollection<DataGridSampleItem> CreateCatalog(int count)\n" +
                                               "            {\n" +
                                               "                ObservableCollection<DataGridSampleItem> items = new();\n" +
                                               "                for (int i = 0; i < count; i++)\n" +
                                               "                {\n" +
                                               "                    items.Add(new DataGridSampleItem\n" +
                                               "                    {\n" +
                                               "                        Name = \"Product \" + (i + 1).ToString(CultureInfo.InvariantCulture),\n" +
                                               "                        Category = Categories[i % Categories.Length],\n" +
                                               "                        Supplier = Suppliers[i % Suppliers.Length],\n" +
                                               "                        Quantity = i * 7 % 120,\n" +
                                               "                        InStock = i % 3 != 0,\n" +
                                               "                        Rating = i % 5 + 1,\n" +
                                               "                        Progress = i * 13 % 101,\n" +
                                               "                    });\n" +
                                               "                }\n" +
                                               "\n" +
                                               "                return items;\n" +
                                               "            }\n" +
                                               "        }\n";

        private readonly ListCollectionView _groupedView;
        private readonly ObservableCollection<DataGridSampleItem> _editableRows = [];
        private string? _rowEditColumn;

        public GalleryDataGridPage()
        {
            InitializeComponent();

            BasicDataGrid.ItemsSource = DataGridSampleItem.CreateCatalog(1000);

            _groupedView = new ListCollectionView(DataGridSampleItem.CreateCatalog(40));
            _groupedView.GroupDescriptions.Add(new PropertyGroupDescription(nameof(DataGridSampleItem.Category)));
            GroupedDataGrid.ItemsSource = _groupedView;

            RestoreEditableRows();
            EditableDataGrid.ItemsSource = _editableRows;

            DemoSamplePageWiring.Apply(
                (DependencyObject)Content,
                new DemoSampleSource(1, BasicXamlSource, BasicCSharpSource),
                new DemoSampleSource(2, GroupedXamlSource, GroupedCSharpSource),
                new DemoSampleSource(3, EditableXamlSource, EditableCSharpSource));
        }

        private void EditingSample_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            EditingSample.SetRightRailBelow(e.NewSize.Width < EditingRailBreakWidth);
        }

        private void GroupFilterTextBox_TextChanged(object sender, TextChangedEventArgs e)
        {
            string filter = GroupFilterTextBox.Text.Trim();
            _groupedView.Filter = filter.Length is 0
                ? null
                : item => item is DataGridSampleItem product
                    && CultureInfo.InvariantCulture.CompareInfo.IndexOf(product.Name, filter, CompareOptions.IgnoreCase) >= 0;
        }

        private void ExpandAllGroups_Click(object sender, RoutedEventArgs e)
        {
            GroupedDataGrid.ExpandAllGroups();
        }

        private void CollapseAllGroups_Click(object sender, RoutedEventArgs e)
        {
            GroupedDataGrid.CollapseAllGroups();
        }

        private void EditableDataGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
        {
            if (e.EditAction is not DataGridEditAction.Commit)
            {
                EditResultText.Text = "Edit cancelled.";
                return;
            }

            // The ending events are raised before the commit, so the item still holds the old value and
            // validation has not run yet. Look again once the commit has settled.
            string column = e.Column.Header as string ?? string.Empty;
            DataGridCell? cell = e.EditingElement.Parent as DataGridCell;
            object row = e.Row.Item;
            new DispatcherSynchronizationContext(Dispatcher, DispatcherPriority.Background).Post(_ => OnCellCommitSettled(cell, column, row), state: null);
        }

        private void EditableDataGrid_RowEditEnding(object sender, DataGridRowEditEndingEventArgs e)
        {
            if (e.EditAction is DataGridEditAction.Commit)
            {
                object row = e.Row.Item;
                new DispatcherSynchronizationContext(Dispatcher, DispatcherPriority.Background).Post(_ => ReportEditResult(row), state: null);
            }
            else
            {
                _rowEditColumn = null;
                EditResultText.Text = "Edit cancelled.";
            }
        }

        private void OnCellCommitSettled(DataGridCell? cell, string column, object row)
        {
            // A cell that is still editing failed to commit (for example "abc" in Quantity), so it is
            // not an edit. The column named is the first one committed since the row started editing.
            if (cell?.IsEditing is true)
            {
                return;
            }

            _rowEditColumn ??= column;
            ReportEditResult(row);
        }

        private void ReportEditResult(object row)
        {
            // Nothing recorded means no cell committed in this row session, for example Escape on the
            // only edit followed by leaving the row. A cell committed with its row still pending (for
            // example after Tab) leaves the source unchanged until the row commits, which reports it.
            if (_rowEditColumn is not string column
                || row is not DataGridSampleItem item
                || EditableDataGrid.ItemContainerGenerator.ContainerFromItem(item) is DataGridRow { IsEditing: true })
            {
                return;
            }

            _rowEditColumn = null;
            string? error = item.GetErrors(nameof(DataGridSampleItem.Name)).Cast<string>()
                .Concat(item.GetErrors(nameof(DataGridSampleItem.Quantity)).Cast<string>())
                .FirstOrDefault();
            EditResultText.Text = error is null
                ? "Edited " + column + " on " + item.Name + "."
                : "Validation error: " + error;
        }

        private void ClearRows_Click(object sender, RoutedEventArgs e)
        {
            foreach (DataGridSampleItem item in _editableRows)
            {
                item.PropertyChanged -= EditableRow_PropertyChanged;
            }

            _editableRows.Clear();
        }

        private void RestoreRows_Click(object sender, RoutedEventArgs e)
        {
            RestoreEditableRows();
        }

        private void RestoreEditableRows()
        {
            foreach (DataGridSampleItem existing in _editableRows)
            {
                existing.PropertyChanged -= EditableRow_PropertyChanged;
            }

            _editableRows.Clear();
            foreach (DataGridSampleItem item in DataGridSampleItem.CreateCatalog(8))
            {
                item.PropertyChanged += EditableRow_PropertyChanged;
                _editableRows.Add(item);
            }
        }

        private void EditableRow_PropertyChanged(object? sender, System.ComponentModel.PropertyChangedEventArgs e)
        {
            if (string.Equals(e.PropertyName, nameof(DataGridSampleItem.Rating), StringComparison.Ordinal) && sender is DataGridSampleItem item)
            {
                EditResultText.Text = item.Name + " rating: " + item.Rating.ToString(CultureInfo.CurrentCulture);
            }
        }
    }
}
