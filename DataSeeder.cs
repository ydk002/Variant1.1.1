using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using UMFST.MIP.BookStore.Data;
using UMFST.MIP.BookStore.Models;

namespace UMFST.MIP.BookStore.Utilities
{
    public class DataSeeder
    {
        public static void SeedFromJson(string jsonFilePath)
        {
            if (!File.Exists(jsonFilePath))
            {
                throw new FileNotFoundException($"JSON file not found: {jsonFilePath}");
            }

            string jsonContent = File.ReadAllText(jsonFilePath);
            var data = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(jsonContent);

            using (var context = new UMFST.MIP.BookStore.Data.AppContext())
            {
                // Clear existing data
                context.ClearAllTables();

                // Seed Authors
                if (data.ContainsKey("authors"))
                {
                    var authors = JsonSerializer.Deserialize<List<Dictionary<string, object>>>(data["authors"].GetRawText());
                    foreach (var authorData in authors)
                    {
                        var author = new Author
                        {
                            Name = authorData["name"].ToString()
                        };
                        context.AddAuthor(author);
                    }
                }

                // Seed Books
                if (data.ContainsKey("books"))
                {
                    var books = JsonSerializer.Deserialize<List<Dictionary<string, object>>>(data["books"].GetRawText());
                    foreach (var bookData in books)
                    {
                        var book = new Book
                        {
                            Title = bookData["title"].ToString(),
                            Category = bookData["category"].ToString(),
                            Price = Convert.ToDecimal(bookData["price"]),
                            Stock = Convert.ToInt32(bookData["stock"]),
                            AuthorId = Convert.ToInt32(bookData["authorId"])
                        };
                        context.AddBook(book);
                    }
                }

                // Seed Customers
                if (data.ContainsKey("customers"))
                {
                    var customers = JsonSerializer.Deserialize<List<Dictionary<string, object>>>(data["customers"].GetRawText());
                    foreach (var customerData in customers)
                    {
                        var customer = new Customer
                        {
                            Name = customerData["name"].ToString()
                        };
                        context.AddCustomer(customer);
                    }
                }

                // Note: You'll need to add methods for Orders, OrderItems, Payments, Employees, and Stores
                // to your AppContext class similar to AddBook, AddAuthor, and AddCustomer
            }
        }
    }
}

