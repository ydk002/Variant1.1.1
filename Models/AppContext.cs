using System;
using System.Collections.Generic;
using System.Data.SQLite;
using System.IO;
using UMFST.MIP.BookStore.Models;

namespace UMFST.MIP.BookStore.Data
{
    public class AppContext : IDisposable
    {
        private readonly string _connectionString;
        private SQLiteConnection _connection;

        public AppContext()
        {
            _connectionString = "Data Source=BookStoreDB.sqlite;Version=3;";
            InitializeDatabase();
        }

        private SQLiteConnection GetConnection()
        {
            if (_connection == null || _connection.State != System.Data.ConnectionState.Open)
            {
                _connection = new SQLiteConnection(_connectionString);
                _connection.Open();
            }
            return _connection;
        }

        private void InitializeDatabase()
        {
            if (!File.Exists("BookStoreDB.sqlite"))
            {
                SQLiteConnection.CreateFile("BookStoreDB.sqlite");
                CreateTables();
            }
        }

        private void CreateTables()
        {
            using (var conn = new SQLiteConnection(_connectionString))
            {
                conn.Open();

                string createTables = @"
                    CREATE TABLE IF NOT EXISTS Authors (
                        AuthorId INTEGER PRIMARY KEY AUTOINCREMENT,
                        Name TEXT NOT NULL
                    );

                    CREATE TABLE IF NOT EXISTS Books (
                        BookId INTEGER PRIMARY KEY AUTOINCREMENT,
                        Title TEXT NOT NULL,
                        Category TEXT,
                        Price REAL NOT NULL,
                        Stock INTEGER NOT NULL,
                        AuthorId INTEGER,
                        FOREIGN KEY (AuthorId) REFERENCES Authors(AuthorId)
                    );

                    CREATE TABLE IF NOT EXISTS Customers (
                        CustomerId INTEGER PRIMARY KEY AUTOINCREMENT,
                        Name TEXT
                    );

                    CREATE TABLE IF NOT EXISTS Orders (
                        OrderId INTEGER PRIMARY KEY AUTOINCREMENT,
                        Date TEXT NOT NULL,
                        Completed INTEGER NOT NULL,
                        CustomerId INTEGER,
                        FOREIGN KEY (CustomerId) REFERENCES Customers(CustomerId)
                    );

                    CREATE TABLE IF NOT EXISTS OrderItems (
                        OrderItemId INTEGER PRIMARY KEY AUTOINCREMENT,
                        Quantity INTEGER NOT NULL,
                        UnitPrice REAL NOT NULL,
                        Discount REAL NOT NULL,
                        BookId INTEGER,
                        OrderId INTEGER,
                        FOREIGN KEY (BookId) REFERENCES Books(BookId),
                        FOREIGN KEY (OrderId) REFERENCES Orders(OrderId)
                    );

                    CREATE TABLE IF NOT EXISTS Payments (
                        PaymentId INTEGER PRIMARY KEY AUTOINCREMENT,
                        Amount REAL NOT NULL,
                        Date TEXT NOT NULL,
                        Method TEXT,
                        OrderId INTEGER,
                        FOREIGN KEY (OrderId) REFERENCES Orders(OrderId)
                    );

                    CREATE TABLE IF NOT EXISTS Employees (
                        EmployeeId INTEGER PRIMARY KEY AUTOINCREMENT,
                        Name TEXT
                    );

                    CREATE TABLE IF NOT EXISTS Stores (
                        StoreId INTEGER PRIMARY KEY AUTOINCREMENT,
                        Name TEXT,
                        Currency TEXT
                    );
                ";

                using (var cmd = new SQLiteCommand(createTables, conn))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }

        // --- BOOKS ---
        public List<Book> GetAllBooks()
        {
            var books = new List<Book>();
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(@"
                SELECT b.BookId, b.Title, b.Category, b.Price, b.Stock, b.AuthorId, a.Name as AuthorName
                FROM Books b
                LEFT JOIN Authors a ON b.AuthorId = a.AuthorId", conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    books.Add(new Book
                    {
                        BookId = reader.GetInt32(0),
                        Title = reader.GetString(1),
                        Category = reader.IsDBNull(2) ? null : reader.GetString(2),
                        Price = reader.GetDecimal(3),
                        Stock = reader.GetInt32(4),
                        AuthorId = reader.IsDBNull(5) ? (int?)null : reader.GetInt32(5),
                        Author = reader.IsDBNull(5) ? null : new Author
                        {
                            AuthorId = reader.GetInt32(5),
                            Name = reader.GetString(6)
                        }
                    });
                }
            }
            return books;
        }

        public Book GetBookById(int bookId)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(@"
                SELECT b.BookId, b.Title, b.Category, b.Price, b.Stock, b.AuthorId, a.Name as AuthorName
                FROM Books b
                LEFT JOIN Authors a ON b.AuthorId = a.AuthorId
                WHERE b.BookId = @BookId", conn))
            {
                cmd.Parameters.AddWithValue("@BookId", bookId);
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new Book
                        {
                            BookId = reader.GetInt32(0),
                            Title = reader.GetString(1),
                            Category = reader.IsDBNull(2) ? null : reader.GetString(2),
                            Price = reader.GetDecimal(3),
                            Stock = reader.GetInt32(4),
                            AuthorId = reader.IsDBNull(5) ? (int?)null : reader.GetInt32(5),
                            Author = reader.IsDBNull(5) ? null : new Author
                            {
                                AuthorId = reader.GetInt32(5),
                                Name = reader.GetString(6)
                            }
                        };
                    }
                }
            }
            return null;
        }

        public void UpdateBookStock(int bookId, int newStock)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("UPDATE Books SET Stock = @Stock WHERE BookId = @BookId", conn))
            {
                cmd.Parameters.AddWithValue("@Stock", newStock);
                cmd.Parameters.AddWithValue("@BookId", bookId);
                cmd.ExecuteNonQuery();
            }
        }

        public void AddBook(Book book)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(@"
                INSERT INTO Books (Title, Category, Price, Stock, AuthorId)
                VALUES (@Title, @Category, @Price, @Stock, @AuthorId)", conn))
            {
                cmd.Parameters.AddWithValue("@Title", book.Title);
                cmd.Parameters.AddWithValue("@Category", book.Category ?? (object)DBNull.Value);
                cmd.Parameters.AddWithValue("@Price", book.Price);
                cmd.Parameters.AddWithValue("@Stock", book.Stock);
                cmd.Parameters.AddWithValue("@AuthorId", book.AuthorId ?? (object)DBNull.Value);
                cmd.ExecuteNonQuery();
            }
        }

        // --- AUTHORS ---
        public List<Author> GetAllAuthors()
        {
            var authors = new List<Author>();
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("SELECT AuthorId, Name FROM Authors", conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    authors.Add(new Author
                    {
                        AuthorId = reader.GetInt32(0),
                        Name = reader.GetString(1)
                    });
                }
            }
            return authors;
        }

        public void AddAuthor(Author author)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("INSERT INTO Authors (Name) VALUES (@Name)", conn))
            {
                cmd.Parameters.AddWithValue("@Name", author.Name);
                cmd.ExecuteNonQuery();
            }
        }

        public Author GetAuthorByName(string name)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("SELECT AuthorId, Name FROM Authors WHERE Name = @Name", conn))
            {
                cmd.Parameters.AddWithValue("@Name", name);
                using (var reader = cmd.ExecuteReader())
                {
                    if (reader.Read())
                    {
                        return new Author
                        {
                            AuthorId = reader.GetInt32(0),
                            Name = reader.GetString(1)
                        };
                    }
                }
            }
            return null;
        }

        // --- ORDERS ---
        public List<Order> GetAllOrders()
        {
            var orders = new List<Order>();
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(@"
                SELECT o.OrderId, o.Date, o.Completed, o.CustomerId, c.Name as CustomerName
                FROM Orders o
                LEFT JOIN Customers c ON o.CustomerId = c.CustomerId", conn))
            using (var reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    orders.Add(new Order
                    {
                        OrderId = reader.GetInt32(0),
                        Date = DateTime.Parse(reader.GetString(1)),
                        Completed = reader.GetInt32(2) == 1,
                        CustomerId = reader.IsDBNull(3) ? (int?)null : reader.GetInt32(3),
                        Customer = reader.IsDBNull(3) ? null : new Customer
                        {
                            CustomerId = reader.GetInt32(3),
                            Name = reader.GetString(4)
                        }
                    });
                }
            }
            return orders;
        }

        public Order GetOrderById(int orderId)
        {
            Order order = null;
            using (var conn = GetConnection())
            {
                using (var cmd = new SQLiteCommand(@"
                    SELECT o.OrderId, o.Date, o.Completed, o.CustomerId, c.Name as CustomerName
                    FROM Orders o
                    LEFT JOIN Customers c ON o.CustomerId = c.CustomerId
                    WHERE o.OrderId = @OrderId", conn))
                {
                    cmd.Parameters.AddWithValue("@OrderId", orderId);
                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            order = new Order
                            {
                                OrderId = reader.GetInt32(0),
                                Date = DateTime.Parse(reader.GetString(1)),
                                Completed = reader.GetInt32(2) == 1,
                                CustomerId = reader.IsDBNull(3) ? (int?)null : reader.GetInt32(3),
                                Customer = reader.IsDBNull(3) ? null : new Customer
                                {
                                    CustomerId = reader.GetInt32(3),
                                    Name = reader.GetString(4)
                                },
                                Items = new List<OrderItem>()
                            };
                        }
                    }
                }

                if (order != null)
                {
                    using (var cmd = new SQLiteCommand(@"
                        SELECT oi.OrderItemId, oi.Quantity, oi.UnitPrice, oi.Discount, oi.BookId, b.Title
                        FROM OrderItems oi
                        LEFT JOIN Books b ON oi.BookId = b.BookId
                        WHERE oi.OrderId = @OrderId", conn))
                    {
                        cmd.Parameters.AddWithValue("@OrderId", orderId);
                        using (var reader = cmd.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                order.Items.Add(new OrderItem
                                {
                                    OrderItemId = reader.GetInt32(0),
                                    Quantity = reader.GetInt32(1),
                                    UnitPrice = reader.GetDecimal(2),
                                    Discount = reader.GetDecimal(3),
                                    BookId = reader.IsDBNull(4) ? (int?)null : reader.GetInt32(4),
                                    Book = reader.IsDBNull(4) ? null : new Book
                                    {
                                        BookId = reader.GetInt32(4),
                                        Title = reader.GetString(5)
                                    }
                                });
                            }
                        }
                    }
                }
            }
            return order;
        }

        // --- CUSTOMERS ---
        public void AddCustomer(Customer customer)
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("INSERT INTO Customers (Name) VALUES (@Name)", conn))
            {
                cmd.Parameters.AddWithValue("@Name", customer.Name);
                cmd.ExecuteNonQuery();
            }
        }

        // --- REPORTS ---
        public decimal GetTotalSales()
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(@"
                SELECT SUM(oi.Quantity * oi.UnitPrice - oi.Discount)
                FROM OrderItems oi
                INNER JOIN Orders o ON oi.OrderId = o.OrderId
                WHERE o.Completed = 1", conn))
            {
                var result = cmd.ExecuteScalar();
                return result == DBNull.Value ? 0 : Convert.ToDecimal(result);
            }
        }

        public List<Book> GetLowStockBooks(int threshold = 5)
        {
            var books = new List<Book>();
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand("SELECT BookId, Title, Stock FROM Books WHERE Stock < @Threshold", conn))
            {
                cmd.Parameters.AddWithValue("@Threshold", threshold);
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        books.Add(new Book
                        {
                            BookId = reader.GetInt32(0),
                            Title = reader.GetString(1),
                            Stock = reader.GetInt32(2)
                        });
                    }
                }
            }
            return books;
        }

        public (string Title, int Sold) GetBestSellingBook()
        {
            using (var conn = GetConnection())
            using (var cmd = new SQLiteCommand(@"
                SELECT b.Title, SUM(oi.Quantity) as TotalSold
                FROM OrderItems oi
                INNER JOIN Books b ON oi.BookId = b.BookId
                GROUP BY b.Title
                ORDER BY TotalSold DESC
                LIMIT 1", conn))
            using (var reader = cmd.ExecuteReader())
            {
                if (reader.Read())
                {
                    return (reader.GetString(0), reader.GetInt32(1));
                }
            }
            return (null, 0);
        }

        // --- DATABASE MANAGEMENT ---
        public void DeleteDatabase()
        {
            Dispose();
            if (File.Exists("BookStoreDB.sqlite"))
            {
                File.Delete("BookStoreDB.sqlite");
            }
        }

        public void ClearAllTables()
        {
            using (var conn = GetConnection())
            {
                string[] tables = { "Payments", "OrderItems", "Orders", "Customers", "Books", "Authors", "Employees", "Stores" };
                foreach (var table in tables)
                {
                    using (var cmd = new SQLiteCommand($"DELETE FROM {table}", conn))
                    {
                        cmd.ExecuteNonQuery();
                    }
                }
            }
        }

        public void Dispose()
        {
            _connection?.Close();
            _connection?.Dispose();
        }
    }

    // Keep mock data for fallback
    public static class MockData
    {
        public static List<Book> GetBooks()
        {
            return new List<Book>
            {
                new Book { BookId = 1, Title = "Sample Book 1", Category = "Fiction", Price = 19.99m, Stock = 10, AuthorId = 1, Author = new Author { AuthorId = 1, Name = "John Doe" } },
                new Book { BookId = 2, Title = "Sample Book 2", Category = "Science", Price = 29.99m, Stock = 5, AuthorId = 2, Author = new Author { AuthorId = 2, Name = "Jane Smith" } },
                new Book { BookId = 3, Title = "Sample Book 3", Category = "History", Price = 24.99m, Stock = 8, AuthorId = 1, Author = new Author { AuthorId = 1, Name = "John Doe" } }
            };
        }
    }
}
