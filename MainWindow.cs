using System;
using System.Data.Entity;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using UMFST.MIP.BookStore.Data;
using UMFST.MIP.BookStore.Models;
using Newtonsoft.Json;
using DB = UMFST.MIP.BookStore.Data;

namespace UMFST.MIP.BookStore
{
    public partial class MainWindow : Form
    {
        public MainWindow()
        {
            InitializeComponent();
            InitializeCustomControls();
            
            // Initialize database and load data with error handling
            try
            {
                LoadBooks();
                LoadOrders();
                LoadReports();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Failed to load initial data: {ex.Message}\n\nThe database might not be initialized.", 
                                "Startup Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void MainWindow_Load(object sender, EventArgs e)
        {
            // This can be empty for now
        }

        private void InitializeCustomControls()
        {
            // --- TabControl ---
            TabControl tabControl = new TabControl { Dock = DockStyle.Fill };

            // --- Tabs ---
            TabPage tabBooks = new TabPage("Books");
            TabPage tabOrders = new TabPage("Orders");
            TabPage tabReports = new TabPage("Reports");

            tabControl.TabPages.Add(tabBooks);
            tabControl.TabPages.Add(tabOrders);
            tabControl.TabPages.Add(tabReports);

            // --- Books Tab Controls ---
            DataGridView dgvBooks = new DataGridView
            {
                Name = "dgvBooks",
                Location = new Point(10, 50),
                Size = new Size(840, 400),
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };

            TextBox txtSearch = new TextBox
            {
                Name = "txtSearch",
                Location = new Point(10, 10),
                Width = 300
            };

            Button btnSearch = new Button
            {
                Name = "btnSearch",
                Text = "Search",
                Location = new Point(320, 10),
                Width = 100
            };
            btnSearch.Click += BtnSearch_Click;

            Button btnRestock = new Button
            {
                Name = "btnRestock",
                Text = "Restock +10",
                Location = new Point(430, 10),
                Width = 120
            };
            btnRestock.Click += BtnRestock_Click;

            tabBooks.Controls.Add(dgvBooks);
            tabBooks.Controls.Add(txtSearch);
            tabBooks.Controls.Add(btnSearch);
            tabBooks.Controls.Add(btnRestock);

            // --- Orders Tab Controls ---
            DataGridView dgvOrders = new DataGridView
            {
                Name = "dgvOrders",
                Location = new Point(10, 10),
                Size = new Size(420, 450),
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect
            };
            dgvOrders.SelectionChanged += DgvOrders_SelectionChanged;

            DataGridView dgvOrderItems = new DataGridView
            {
                Name = "dgvOrderItems",
                Location = new Point(440, 10),
                Size = new Size(410, 400),
                ReadOnly = true
            };

            Label lblOrderTotal = new Label
            {
                Name = "lblOrderTotal",
                Location = new Point(440, 420),
                AutoSize = true,
                Text = "Total: 0"
            };

            tabOrders.Controls.Add(dgvOrders);
            tabOrders.Controls.Add(dgvOrderItems);
            tabOrders.Controls.Add(lblOrderTotal);

            // --- Reports Tab Controls ---
            Label lblTotalSales = new Label
            {
                Name = "lblTotalSales",
                Location = new Point(10, 10),
                AutoSize = true
            };

            ListBox lbLowStock = new ListBox
            {
                Name = "lbLowStock",
                Location = new Point(10, 60),
                Size = new Size(300, 300)
            };

            Label lblBestSeller = new Label
            {
                Name = "lblBestSeller",
                Location = new Point(10, 380),
                AutoSize = true
            };

            Button btnExportReport = new Button
            {
                Name = "btnExportReport",
                Text = "Export Report",
                Location = new Point(10, 420),
                Width = 150
            };
            btnExportReport.Click += BtnExportReport_Click;

            tabReports.Controls.Add(lblTotalSales);
            tabReports.Controls.Add(lbLowStock);
            tabReports.Controls.Add(lblBestSeller);
            tabReports.Controls.Add(btnExportReport);

            // --- Reset DB Button ---
            Button btnResetDatabase = new Button
            {
                Name = "btnResetDatabase",
                Text = "Reset Database (Reimport JSON)",
                Dock = DockStyle.Bottom,
                Height = 40
            };
            btnResetDatabase.Click += BtnResetDatabase_Click;

            // --- Add controls to Form ---
            this.Controls.Add(tabControl);
            this.Controls.Add(btnResetDatabase);

            // Optional: set Form size
            this.Size = new Size(880, 550);
        }

        // --- Step 3a: Search Books (UPDATED FOR ADO.NET) ---
        private void BtnSearch_Click(object sender, EventArgs e)
        {
            var txtSearch = this.Controls.Find("txtSearch", true).FirstOrDefault() as TextBox;
            var dgvBooks = this.Controls.Find("dgvBooks", true).FirstOrDefault() as DataGridView;

            if (txtSearch == null || dgvBooks == null)
                return;

            string searchTerm = txtSearch.Text.Trim().ToLower();

            try
            {
                using (var db = new DB.AppContext())
                {
                    var books = db.GetAllBooks();

                    if (!string.IsNullOrEmpty(searchTerm))
                    {
                        books = books.Where(b =>
                            b.Title.ToLower().Contains(searchTerm) ||
                            (b.Author != null && b.Author.Name.ToLower().Contains(searchTerm))
                        ).ToList();
                    }

                    dgvBooks.DataSource = books.Select(b => new
                    {
                        b.BookId,
                        b.Title,
                        Author = b.Author != null ? b.Author.Name : "(unknown)",
                        b.Price,
                        b.Stock
                    }).ToList();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading books: {ex.Message}\n\nStack: {ex.StackTrace}", 
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // --- Step 3b: Restock Books (UPDATED FOR ADO.NET) ---
        private void BtnRestock_Click(object sender, EventArgs e)
        {
            var dgvBooks = this.Controls.Find("dgvBooks", true).FirstOrDefault() as DataGridView;
            if (dgvBooks == null || dgvBooks.SelectedRows.Count == 0)
                return;

            try
            {
                int bookId = (int)dgvBooks.SelectedRows[0].Cells["BookId"].Value;

                using (var db = new DB.AppContext())
                {
                    var book = db.GetBookById(bookId);
                    if (book != null)
                    {
                        db.UpdateBookStock(bookId, book.Stock + 10);
                        MessageBox.Show($"Restocked '{book.Title}'. New stock: {book.Stock + 10}", 
                                        "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }

                BtnSearch_Click(null, null); // Refresh grid
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error restocking book: {ex.Message}", 
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // --- Load Books initially ---
        private void LoadBooks()
        {
            BtnSearch_Click(null, null);
        }

        // --- Load Orders (UPDATED FOR ADO.NET) ---
        private void LoadOrders()
        {
            var dgvOrders = this.Controls.Find("dgvOrders", true).FirstOrDefault() as DataGridView;
            if (dgvOrders == null)
                return;

            try
            {
                using (var db = new DB.AppContext())
                {
                    var orders = db.GetAllOrders();

                    dgvOrders.DataSource = orders.Select(o => new
                    {
                        o.OrderId,
                        Customer = o.Customer != null ? o.Customer.Name : "(unknown)",
                        Date = o.Date.ToShortDateString(),
                        Completed = o.Completed
                    }).ToList();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading orders: {ex.Message}", 
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // --- Order selection changed (UPDATED FOR ADO.NET) ---
        private void DgvOrders_SelectionChanged(object sender, EventArgs e)
        {
            var dgvOrders = this.Controls.Find("dgvOrders", true).FirstOrDefault() as DataGridView;
            var dgvOrderItems = this.Controls.Find("dgvOrderItems", true).FirstOrDefault() as DataGridView;
            var lblOrderTotal = this.Controls.Find("lblOrderTotal", true).FirstOrDefault() as Label;

            if (dgvOrders == null || dgvOrderItems == null || lblOrderTotal == null)
                return;

            if (dgvOrders.SelectedRows.Count == 0)
                return;

            try
            {
                int orderId = (int)dgvOrders.SelectedRows[0].Cells["OrderId"].Value;

                using (var db = new DB.AppContext())
                {
                    var order = db.GetOrderById(orderId);
                    if (order != null)
                    {
                        dgvOrderItems.DataSource = order.Items.Select(i => new
                        {
                            i.OrderItemId,
                            Book = i.Book != null ? i.Book.Title : "(unknown)",
                            i.Quantity,
                            i.UnitPrice,
                            i.Discount
                        }).ToList();

                        decimal total = order.Items.Sum(i => i.Quantity * i.UnitPrice - i.Discount);
                        lblOrderTotal.Text = $"Total: {total:C}";
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading order details: {ex.Message}", 
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // --- Reports (UPDATED FOR ADO.NET) ---
        private void LoadReports()
        {
            var lblTotalSales = this.Controls.Find("lblTotalSales", true).FirstOrDefault() as Label;
            var lbLowStock = this.Controls.Find("lbLowStock", true).FirstOrDefault() as ListBox;
            var lblBestSeller = this.Controls.Find("lblBestSeller", true).FirstOrDefault() as Label;

            if (lblTotalSales == null || lbLowStock == null || lblBestSeller == null)
                return;

            try
            {
                using (var db = new DB.AppContext())
                {
                    // Total Sales
                    decimal totalSales = db.GetTotalSales();
                    lblTotalSales.Text = $"Total Sales: {totalSales:C}";

                    // Low Stock Books
                    lbLowStock.Items.Clear();
                    var lowStockBooks = db.GetLowStockBooks(5);
                    foreach (var b in lowStockBooks)
                        lbLowStock.Items.Add($"{b.Title} ({b.Stock} left)");

                    // Best Seller
                    var bestSeller = db.GetBestSellingBook();
                    lblBestSeller.Text = bestSeller.Title != null 
                        ? $"Best-selling: {bestSeller.Title} ({bestSeller.Sold} units sold)" 
                        : "Best-selling: N/A";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error loading reports: {ex.Message}", 
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // --- Export report ---
        private void BtnExportReport_Click(object sender, EventArgs e)
        {
            try
            {
                string path = "sales_report.txt";

                var lblTotalSales = this.Controls.Find("lblTotalSales", true).FirstOrDefault() as Label;
                var lbLowStock = this.Controls.Find("lbLowStock", true).FirstOrDefault() as ListBox;
                var lblBestSeller = this.Controls.Find("lblBestSeller", true).FirstOrDefault() as Label;

                using (StreamWriter sw = new StreamWriter(path))
                {
                    sw.WriteLine("BOOKVERSE REPORT (2025)");
                    sw.WriteLine("=======================");
                    sw.WriteLine(lblTotalSales.Text);
                    sw.WriteLine("Books below stock threshold (5):");
                    foreach (var item in lbLowStock.Items)
                        sw.WriteLine($"- {item}");
                    sw.WriteLine(lblBestSeller.Text);
                }

                MessageBox.Show($"Report exported to {path}", "Export Complete", 
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error exporting report: {ex.Message}", 
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // --- Reset Database (UPDATED FOR ADO.NET) ---
        private void BtnResetDatabase_Click(object sender, EventArgs e)
        {
            if (MessageBox.Show("This will delete all data and re-import JSON. Continue?", 
                                "Reset Database", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            try
            {
                using (var db = new DB.AppContext())
                {
                    db.DeleteDatabase();
                }

                // Reinitialize database (will create tables)
                using (var db = new DB.AppContext())
                {
                    // Database is created in constructor
                }

                ImportJsonData();
                LoadBooks();
                LoadOrders();
                LoadReports();
                
                MessageBox.Show("Database reset and JSON re-imported.", "Reset Complete", 
                                MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error resetting database: {ex.Message}\n\nStack: {ex.StackTrace}", 
                                "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    
        // --- Import JSON (UPDATED FOR ADO.NET) ---
        private void ImportJsonData()
        {
            try
            {
                string jsonPath = "data_bookstore_final.json";
                if (!File.Exists(jsonPath))
                {
                    MessageBox.Show($"JSON file not found: {jsonPath}", "Warning", 
                                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                string json = File.ReadAllText(jsonPath);
                dynamic root = JsonConvert.DeserializeObject(json);

                using (var db = new DB.AppContext())
                {
                    // Clear all tables
                    db.ClearAllTables();

                    // Add Authors
                    foreach (var a in root.authors)
                    {
                        try
                        {
                            db.AddAuthor(new Author { Name = a.name.ToString() });
                        }
                        catch (Exception ex)
                        {
                            File.AppendAllText("invalid_bookstore.txt", 
                                $"Author Error: {a.ToString()} - {ex.Message}{Environment.NewLine}");
                        }
                    }

                    // Add Books
                    foreach (var b in root.books)
                    {
                        try
                        {
                            int? authorId = null;
                            var authorName = b.author?.ToString();
                            if (!string.IsNullOrEmpty(authorName))
                            {
                                var author = db.GetAuthorByName(authorName);
                                if (author != null) 
                                    authorId = author.AuthorId;
                            }

                            db.AddBook(new Book
                            {
                                Title = b.title.ToString(),
                                Category = b.category?.ToString(),
                                Price = (decimal)b.price,
                                Stock = (int)b.stock,
                                AuthorId = authorId
                            });
                        }
                        catch (Exception ex)
                        {
                            File.AppendAllText("invalid_bookstore.txt", 
                                $"Book Error: {b.ToString()} - {ex.Message}{Environment.NewLine}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error importing JSON: {ex.Message}", "Error", 
                                MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
