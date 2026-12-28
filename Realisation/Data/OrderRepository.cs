using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using Realisation.Models;

namespace Realisation.Data
{
    public class OrderRepository
    {
        public List<OrderCostItem> GetOrderCosts()
        {
            const string sql = @"
                SELECT IdZakaza,
                       NomerZakaza,
                       DataZakaza,
                       Zakazchik,
                       Ispolnitel,
                       OformilPolzovatel,
                       Produkciya,
                       KolichestvoPoziciy,
                       ObshcheeKolichestvo,
                       StoimostMaterialov,
                       PolnayaStoimost
                FROM dbo.vw_StoimostZakaza
                ORDER BY DataZakaza DESC, IdZakaza DESC;";

            DataTable table = DatabaseHelper.ExecuteQuery(sql);
            List<OrderCostItem> items = new List<OrderCostItem>();
            foreach (DataRow row in table.Rows)
            {
                OrderCostItem item = new OrderCostItem();
                item.IdZakaza = Convert.ToInt32(row["IdZakaza"]);
                item.NomerZakaza = Convert.ToString(row["NomerZakaza"]);
                item.DataZakaza = Convert.ToDateTime(row["DataZakaza"]);
                item.Zakazchik = Convert.ToString(row["Zakazchik"]);
                item.Ispolnitel = Convert.ToString(row["Ispolnitel"]);
                item.OformilPolzovatel = Convert.ToString(row["OformilPolzovatel"]);
                item.Produkciya = Convert.ToString(row["Produkciya"]);
                item.KolichestvoPoziciy = Convert.ToInt32(row["KolichestvoPoziciy"]);
                item.ObshcheeKolichestvo = Convert.ToDecimal(row["ObshcheeKolichestvo"]);
                item.StoimostMaterialov = Convert.ToDecimal(row["StoimostMaterialov"]);
                item.PolnayaStoimost = Convert.ToDecimal(row["PolnayaStoimost"]);
                items.Add(item);
            }
            return items;
        }

        public List<CustomerItem> GetBuyers()
        {
            const string sql = @"
                SELECT Id, Naimenovanie, INN, Adres, Telefon
                FROM dbo.Zakazchiki
                WHERE Pokupatel = 1
                ORDER BY Naimenovanie;";

            DataTable table = DatabaseHelper.ExecuteQuery(sql);
            List<CustomerItem> customers = new List<CustomerItem>();
            foreach (DataRow row in table.Rows)
            {
                CustomerItem customer = new CustomerItem();
                customer.Id = Convert.ToInt32(row["Id"]);
                customer.Naimenovanie = Convert.ToString(row["Naimenovanie"]);
                customer.INN = row["INN"] == DBNull.Value ? string.Empty : Convert.ToString(row["INN"]);
                customer.Adres = row["Adres"] == DBNull.Value ? string.Empty : Convert.ToString(row["Adres"]);
                customer.Telefon = row["Telefon"] == DBNull.Value ? string.Empty : Convert.ToString(row["Telefon"]);
                customers.Add(customer);
            }
            return customers;
        }

        public List<ProductItem> GetProductsWithPrice()
        {
            const string sql = @"
                WITH AktualnayaCena AS (
                    SELECT IdProdukcii,
                           Cena,
                           ROW_NUMBER() OVER (
                               PARTITION BY IdProdukcii
                               ORDER BY DataAktualnosti DESC, Id DESC
                           ) AS rn
                    FROM dbo.Ceny
                    WHERE IdProdukcii IS NOT NULL
                )
                SELECT p.Id,
                       p.Kod,
                       p.Naimenovanie,
                       e.Naimenovanie AS EdinicaIzmereniya,
                       ISNULL(ac.Cena, 0) AS Cena
                FROM dbo.Produkciya p
                INNER JOIN dbo.EdinicyIzmereniya e ON e.Id = p.IdEdinicyIzmereniya
                LEFT JOIN AktualnayaCena ac ON ac.IdProdukcii = p.Id AND ac.rn = 1
                ORDER BY p.Naimenovanie;";

            DataTable table = DatabaseHelper.ExecuteQuery(sql);
            List<ProductItem> products = new List<ProductItem>();
            foreach (DataRow row in table.Rows)
            {
                ProductItem product = new ProductItem();
                product.Id = Convert.ToInt32(row["Id"]);
                product.Kod = row["Kod"] == DBNull.Value ? string.Empty : Convert.ToString(row["Kod"]);
                product.Naimenovanie = Convert.ToString(row["Naimenovanie"]);
                product.EdinicaIzmereniya = Convert.ToString(row["EdinicaIzmereniya"]);
                product.Cena = Convert.ToDecimal(row["Cena"]);
                products.Add(product);
            }
            return products;
        }

        public List<SpecificationMaterialItem> GetSpecificationMaterials(int productId)
        {
            const string sql = @"
                WITH CenyMaterialov AS (
                    SELECT IdMateriala,
                           Cena,
                           ROW_NUMBER() OVER (
                               PARTITION BY IdMateriala
                               ORDER BY CASE WHEN TipCeny = N'Учетная' THEN 0 ELSE 1 END,
                                        DataAktualnosti DESC,
                                        Id DESC
                           ) AS rn
                    FROM dbo.Ceny
                    WHERE IdMateriala IS NOT NULL
                )
                SELECT m.Kod AS MaterialKod,
                       m.Naimenovanie AS MaterialNaimenovanie,
                       e.Naimenovanie AS EdinicaIzmereniya,
                       ss.NormaRashoda,
                       s.VyhodProdukcii,
                       ISNULL(cm.Cena, 0) AS CenaMateriala,
                       CAST((ss.NormaRashoda / s.VyhodProdukcii) * ISNULL(cm.Cena, 0) AS DECIMAL(18, 2)) AS StoimostNaEdinicu
                FROM dbo.Specifikacii s
                INNER JOIN dbo.SostavSpecifikacii ss ON ss.IdSpecifikacii = s.Id
                INNER JOIN dbo.Materialy m ON m.Id = ss.IdMateriala
                INNER JOIN dbo.EdinicyIzmereniya e ON e.Id = m.IdEdinicyIzmereniya
                LEFT JOIN CenyMaterialov cm ON cm.IdMateriala = m.Id AND cm.rn = 1
                WHERE s.IdProdukcii = @IdProdukcii
                ORDER BY m.Naimenovanie;";

            DataTable table = DatabaseHelper.ExecuteQuery(sql, new SqlParameter("@IdProdukcii", productId));
            List<SpecificationMaterialItem> items = new List<SpecificationMaterialItem>();
            foreach (DataRow row in table.Rows)
            {
                SpecificationMaterialItem item = new SpecificationMaterialItem();
                item.MaterialKod = row["MaterialKod"] == DBNull.Value ? string.Empty : Convert.ToString(row["MaterialKod"]);
                item.MaterialNaimenovanie = Convert.ToString(row["MaterialNaimenovanie"]);
                item.EdinicaIzmereniya = Convert.ToString(row["EdinicaIzmereniya"]);
                item.NormaRashoda = Convert.ToDecimal(row["NormaRashoda"]);
                item.VyhodProdukcii = Convert.ToDecimal(row["VyhodProdukcii"]);
                item.CenaMateriala = Convert.ToDecimal(row["CenaMateriala"]);
                item.StoimostNaEdinicu = Convert.ToDecimal(row["StoimostNaEdinicu"]);
                items.Add(item);
            }
            return items;
        }

        public string CreateOrder(int customerId, int userId, List<NewOrderLineItem> lines)
        {
            if (lines == null || lines.Count == 0)
            {
                throw new ArgumentException("В заказе должна быть хотя бы одна позиция.");
            }

            using (SqlConnection connection = DatabaseHelper.CreateConnection())
            {
                connection.Open();
                using (SqlTransaction transaction = connection.BeginTransaction())
                {
                    try
                    {
                        const string executorSql = @"
                            SELECT TOP 1 Id
                            FROM dbo.Zakazchiki
                            WHERE Izgotovitel = 1
                            ORDER BY Id;";

                        int executorId;
                        using (SqlCommand execCmd = new SqlCommand(executorSql, connection, transaction))
                        {
                            object execObj = execCmd.ExecuteScalar();
                            if (execObj == null)
                            {
                                throw new InvalidOperationException("В справочнике контрагентов не найден исполнитель (Izgotovitel = 1).");
                            }
                            executorId = Convert.ToInt32(execObj);
                        }

                        const string nextNumberSql = @"
                            SELECT ISNULL(MAX(TRY_CAST(NomerZakaza AS INT)), 0) + 1
                            FROM dbo.Zakazy;";

                        string orderNumber;
                        using (SqlCommand numCmd = new SqlCommand(nextNumberSql, connection, transaction))
                        {
                            orderNumber = Convert.ToString(numCmd.ExecuteScalar());
                        }

                        const string insertOrderSql = @"
                            INSERT INTO dbo.Zakazy (NomerZakaza, DataZakaza, IdZakazchika, IdIspolnitelya, IdPolzovatelya)
                            VALUES (@NomerZakaza, CAST(GETDATE() AS DATE), @IdZakazchika, @IdIspolnitelya, @IdPolzovatelya);
                            SELECT CAST(SCOPE_IDENTITY() AS INT);";

                        int orderId;
                        using (SqlCommand orderCmd = new SqlCommand(insertOrderSql, connection, transaction))
                        {
                            orderCmd.Parameters.AddWithValue("@NomerZakaza", orderNumber);
                            orderCmd.Parameters.AddWithValue("@IdZakazchika", customerId);
                            orderCmd.Parameters.AddWithValue("@IdIspolnitelya", executorId);
                            orderCmd.Parameters.AddWithValue("@IdPolzovatelya", userId);
                            orderId = Convert.ToInt32(orderCmd.ExecuteScalar());
                        }

                        const string insertLineSql = @"
                            INSERT INTO dbo.PoziciiZakaza (IdZakaza, NomerStroki, IdProdukcii, Kolichestvo, Cena)
                            VALUES (@IdZakaza, @NomerStroki, @IdProdukcii, @Kolichestvo, @Cena);";

                        int lineNumber = 1;
                        foreach (NewOrderLineItem line in lines)
                        {
                            using (SqlCommand lineCmd = new SqlCommand(insertLineSql, connection, transaction))
                            {
                                lineCmd.Parameters.AddWithValue("@IdZakaza", orderId);
                                lineCmd.Parameters.AddWithValue("@NomerStroki", lineNumber);
                                lineCmd.Parameters.AddWithValue("@IdProdukcii", line.IdProdukcii);
                                lineCmd.Parameters.AddWithValue("@Kolichestvo", line.Kolichestvo);
                                lineCmd.Parameters.AddWithValue("@Cena", line.Cena);
                                lineCmd.ExecuteNonQuery();
                            }
                            lineNumber++;
                        }

                        transaction.Commit();
                        return orderNumber;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }
    }
}
