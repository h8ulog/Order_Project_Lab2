using Moq;
using Order_Project.Models;
using Order_Project.Services;
using Order_Project.Services.Intefraces;

namespace Order_Project_Tests
{
    public class OrderServiceTests
    {
        private const string DefaultProduct = "Laptop";
        private const string SecondaryProduct = "Mouse";
        private const int DefaultQuantity = 2;
        private const int SecondaryQuantity = 3;
        private const int UpdatedQuantity = 5;
        private const int FirstOrderId = 1;
        private const int NonExistingOrderId = 999;

        private readonly Mock<IInventoryService> _inventoryMock;
        private readonly Mock<IPaymentService> _paymentMock;
        private readonly Mock<INotificationService> _notificationMock;
        private readonly OrderService _service;

        public OrderServiceTests()
        {
            _inventoryMock = new Mock<IInventoryService>();
            _paymentMock = new Mock<IPaymentService>();
            _notificationMock = new Mock<INotificationService>();

            _service = new OrderService(_inventoryMock.Object, _paymentMock.Object, _notificationMock.Object);
        }

        private void SetupSuccessfulOrderDependencies()
        {
            _inventoryMock
                .Setup(i => i.CheckStock(It.IsAny<string>(), It.IsAny<int>()))
                .Returns(true);

            _paymentMock
                .Setup(p => p.ProcessPayment(It.IsAny<Order>()))
                .Returns(true);
        }

        /// <summary>
        /// Перевіряє, що при валідних даних метод CreateOrder повертає не-null об'єкт замовлення.
        /// </summary>
        [Fact]
        public void CreateOrder_ValidInput_ReturnsNotNullOrder()
        {
            SetupSuccessfulOrderDependencies();

            var result = _service.CreateOrder(DefaultProduct, DefaultQuantity);

            Assert.NotNull(result);
        }

        /// <summary>
        /// Перевіряє, що створене замовлення зберігає передану назву товару.
        /// </summary>
        [Fact]
        public void CreateOrder_ValidInput_SetsExpectedProduct()
        {
            SetupSuccessfulOrderDependencies();

            var result = _service.CreateOrder(DefaultProduct, DefaultQuantity);

            Assert.Equal(DefaultProduct, result.Product);
        }

        /// <summary>
        /// Перевіряє, що створене замовлення зберігає передану кількість товару.
        /// </summary>
        [Fact]
        public void CreateOrder_ValidInput_SetsExpectedQuantity()
        {
            SetupSuccessfulOrderDependencies();

            var result = _service.CreateOrder(DefaultProduct, DefaultQuantity);

            Assert.Equal(DefaultQuantity, result.Quantity);
        }

        /// <summary>
        /// Перевіряє, що перше створене замовлення отримує ідентифікатор 1.
        /// </summary>
        [Fact]
        public void CreateOrder_FirstValidOrder_AssignsIdOne()
        {
            SetupSuccessfulOrderDependencies();

            var result = _service.CreateOrder(DefaultProduct, DefaultQuantity);

            Assert.Equal(FirstOrderId, result.Id);
        }

        /// <summary>
        /// Перевіряє, що після успішної оплати замовлення отримує статус IsPaid = true.
        /// </summary>
        [Fact]
        public void CreateOrder_SuccessfulPayment_MarksOrderAsPaid()
        {
            SetupSuccessfulOrderDependencies();

            var result = _service.CreateOrder(DefaultProduct, DefaultQuantity);

            Assert.True(result.IsPaid);
        }

        /// <summary>
        /// Перевіряє, що при створенні валідного замовлення викликається зменшення запасів на складі.
        /// </summary>
        [Fact]
        public void CreateOrder_ValidInput_ReducesStock()
        {
            _inventoryMock
                .Setup(i => i.CheckStock(DefaultProduct, DefaultQuantity))
                .Returns(true);
            _paymentMock
                .Setup(p => p.ProcessPayment(It.Is<Order>(o => o.Product == DefaultProduct && o.Quantity == DefaultQuantity)))
                .Returns(true);

            _service.CreateOrder(DefaultProduct, DefaultQuantity);

            _inventoryMock.Verify(i => i.ReduceStock(DefaultProduct, DefaultQuantity));
        }

        /// <summary>
        /// Перевіряє, що після успішної оплати надсилається підтвердження для оплаченого замовлення.
        /// </summary>
        [Fact]
        public void CreateOrder_SuccessfulPayment_SendsConfirmationForPaidOrder()
        {
            SetupSuccessfulOrderDependencies();

            _service.CreateOrder(DefaultProduct, DefaultQuantity);

            _notificationMock.Verify(n => n.SendConfirmation(It.Is<Order>(o => o.Product == DefaultProduct && o.IsPaid)));
        }

        /// <summary>
        /// Перевіряє, що два послідовні замовлення отримують різні ідентифікатори.
        /// </summary>
        [Fact]
        public void CreateOrder_MultipleValidOrders_AssignsDifferentIds()
        {
            SetupSuccessfulOrderDependencies();

            var first = _service.CreateOrder(DefaultProduct, DefaultQuantity);
            var second = _service.CreateOrder(SecondaryProduct, SecondaryQuantity);

            Assert.NotEqual(first.Id, second.Id);
        }

        /// <summary>
        /// Перевіряє, що при створенні двох замовлень підтвердження надсилається рівно двічі.
        /// </summary>
        [Fact]
        public void CreateOrder_MultipleValidOrders_SendsConfirmationExactlyTwice()
        {
            SetupSuccessfulOrderDependencies();

            _service.CreateOrder(DefaultProduct, DefaultQuantity);
            _service.CreateOrder(SecondaryProduct, SecondaryQuantity);

            _notificationMock.Verify(n => n.SendConfirmation(It.IsAny<Order>()), Times.Exactly(2));
        }

        /// <summary>
        /// Перевіряє, що успішно створене замовлення додається до внутрішньої колекції замовлень.
        /// </summary>
        [Fact]
        public void CreateOrder_ValidInput_AddsOrderToCollection()
        {
            SetupSuccessfulOrderDependencies();

            var order = _service.CreateOrder(DefaultProduct, DefaultQuantity);

            Assert.Contains(order, _service.GetOrders());
        }

        /// <summary>
        /// Перевіряє, що порожня або null-назва товару викликає ArgumentException.
        /// </summary>
        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public void CreateOrder_InvalidProductName_ThrowsArgumentException(string? product)
        {
            Assert.Throws<ArgumentException>(() => _service.CreateOrder(product!, DefaultQuantity));
        }

        /// <summary>
        /// Перевіряє, що непозитивна кількість товару викликає ArgumentException.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(-10)]
        public void CreateOrder_NonPositiveQuantity_ThrowsArgumentException(int quantity)
        {
            Assert.Throws<ArgumentException>(() => _service.CreateOrder(DefaultProduct, quantity));
        }

        /// <summary>
        /// Перевіряє, що за нестачі товару на складі кидається InvalidOperationException.
        /// </summary>
        [Fact]
        public void CreateOrder_NotEnoughStock_ThrowsInvalidOperationException()
        {
            _inventoryMock
                .Setup(i => i.CheckStock(It.IsAny<string>(), It.IsAny<int>()))
                .Returns(false);

            Assert.Throws<InvalidOperationException>(() => _service.CreateOrder(DefaultProduct, DefaultQuantity));
        }

        /// <summary>
        /// Перевіряє, що за нестачі товару на складі оплата не викликається.
        /// </summary>
        [Fact]
        public void CreateOrder_NotEnoughStock_DoesNotProcessPayment()
        {
            _inventoryMock
                .Setup(i => i.CheckStock(It.IsAny<string>(), It.IsAny<int>()))
                .Returns(false);

            Assert.Throws<InvalidOperationException>(() => _service.CreateOrder(DefaultProduct, DefaultQuantity));
            _paymentMock.Verify(p => p.ProcessPayment(It.IsAny<Order>()), Times.Never);
        }

        /// <summary>
        /// Перевіряє, що за нестачі товару на складі зменшення запасів не виконується.
        /// </summary>
        [Fact]
        public void CreateOrder_NotEnoughStock_DoesNotReduceStock()
        {
            _inventoryMock
                .Setup(i => i.CheckStock(It.IsAny<string>(), It.IsAny<int>()))
                .Returns(false);

            Assert.Throws<InvalidOperationException>(() => _service.CreateOrder(DefaultProduct, DefaultQuantity));
            _inventoryMock.Verify(i => i.ReduceStock(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        /// <summary>
        /// Перевіряє, що при помилці оплати товар повертається на склад.
        /// </summary>
        [Fact]
        public void CreateOrder_PaymentFails_RestoresStock()
        {
            _inventoryMock
                .Setup(i => i.CheckStock(DefaultProduct, DefaultQuantity))
                .Returns(true);
            _paymentMock
                .Setup(p => p.ProcessPayment(It.IsAny<Order>()))
                .Returns(false);

            Assert.Throws<InvalidOperationException>(() => _service.CreateOrder(DefaultProduct, DefaultQuantity));
            _inventoryMock.Verify(i => i.IncreaseStock(DefaultProduct, DefaultQuantity), Times.AtLeastOnce);
        }

        /// <summary>
        /// Перевіряє, що при помилці оплати підтвердження замовлення не надсилається.
        /// </summary>
        [Fact]
        public void CreateOrder_PaymentFails_DoesNotSendConfirmation()
        {
            _inventoryMock
                .Setup(i => i.CheckStock(DefaultProduct, DefaultQuantity))
                .Returns(true);
            _paymentMock
                .Setup(p => p.ProcessPayment(It.IsAny<Order>()))
                .Returns(false);

            Assert.Throws<InvalidOperationException>(() => _service.CreateOrder(DefaultProduct, DefaultQuantity));
            _notificationMock.Verify(n => n.SendConfirmation(It.IsAny<Order>()), Times.Never);
        }

        /// <summary>
        /// Перевіряє, що оновлення існуючого замовлення з валідною кількістю повертає true.
        /// </summary>
        [Fact]
        public void UpdateOrder_ExistingOrderAndPositiveQuantity_ReturnsTrue()
        {
            SetupSuccessfulOrderDependencies();
            var order = _service.CreateOrder(DefaultProduct, DefaultQuantity);

            var updated = _service.UpdateOrder(order.Id, UpdatedQuantity);

            Assert.True(updated);
        }

        /// <summary>
        /// Перевіряє, що UpdateOrder встановлює нову кількість товару у замовленні.
        /// </summary>
        [Fact]
        public void UpdateOrder_ExistingOrderAndPositiveQuantity_SetsNewQuantity()
        {
            SetupSuccessfulOrderDependencies();
            var order = _service.CreateOrder(DefaultProduct, DefaultQuantity);

            _service.UpdateOrder(order.Id, UpdatedQuantity);

            Assert.Equal(UpdatedQuantity, order.Quantity);
        }

        /// <summary>
        /// Перевіряє, що після оновлення замовлення його кількість не дорівнює попередній.
        /// </summary>
        [Fact]
        public void UpdateOrder_ExistingOrderAndPositiveQuantity_ChangesOriginalQuantity()
        {
            SetupSuccessfulOrderDependencies();
            var order = _service.CreateOrder(DefaultProduct, DefaultQuantity);

            _service.UpdateOrder(order.Id, UpdatedQuantity);

            Assert.NotEqual(DefaultQuantity, order.Quantity);
        }

        /// <summary>
        /// Перевіряє, що спроба оновити неіснуюче замовлення повертає false.
        /// </summary>
        [Fact]
        public void UpdateOrder_NonExistingOrder_ReturnsFalse()
        {
            var updated = _service.UpdateOrder(NonExistingOrderId, UpdatedQuantity);

            Assert.False(updated);
        }

        /// <summary>
        /// Перевіряє, що спроба оновити кількість замовлення на непозитивне значення повертає false.
        /// </summary>
        [Theory]
        [InlineData(0)]
        [InlineData(-3)]
        public void UpdateOrder_NonPositiveQuantity_ReturnsFalse(int newQuantity)
        {
            SetupSuccessfulOrderDependencies();
            var order = _service.CreateOrder(DefaultProduct, DefaultQuantity);

            var updated = _service.UpdateOrder(order.Id, newQuantity);

            Assert.False(updated);
        }

        /// <summary>
        /// Перевіряє, що видалення існуючого замовлення повертає true.
        /// </summary>
        [Fact]
        public void RemoveOrder_ExistingOrder_ReturnsTrue()
        {
            SetupSuccessfulOrderDependencies();
            var order = _service.CreateOrder(DefaultProduct, DefaultQuantity);

            var removed = _service.RemoveOrder(order.Id);

            Assert.True(removed);
        }

        /// <summary>
        /// Перевіряє, що після видалення єдиного замовлення колекція стає порожньою.
        /// </summary>
        [Fact]
        public void RemoveOrder_OnlyExistingOrder_LeavesEmptyCollection()
        {
            SetupSuccessfulOrderDependencies();
            var order = _service.CreateOrder(DefaultProduct, DefaultQuantity);

            _service.RemoveOrder(order.Id);

            Assert.Empty(_service.GetOrders());
        }

        /// <summary>
        /// Перевіряє, що видалення існуючого замовлення повертає товар на склад рівно один раз.
        /// </summary>
        [Fact]
        public void RemoveOrder_ExistingOrder_RestoresStockExactlyOnce()
        {
            SetupSuccessfulOrderDependencies();
            var order = _service.CreateOrder(DefaultProduct, DefaultQuantity);

            _service.RemoveOrder(order.Id);

            _inventoryMock.Verify(i => i.IncreaseStock(DefaultProduct, DefaultQuantity), Times.Once);
        }

        /// <summary>
        /// Перевіряє, що видалення існуючого замовлення не викликає повернення товару на склад більше одного разу.
        /// </summary>
        [Fact]
        public void RemoveOrder_ExistingOrder_RestoresStockAtMostOnce()
        {
            SetupSuccessfulOrderDependencies();
            var order = _service.CreateOrder(DefaultProduct, DefaultQuantity);

            _service.RemoveOrder(order.Id);

            _inventoryMock.Verify(i => i.IncreaseStock(DefaultProduct, DefaultQuantity), Times.AtMost(1));
        }

        /// <summary>
        /// Перевіряє, що видалення неіснуючого замовлення повертає false.
        /// </summary>
        [Fact]
        public void RemoveOrder_NonExistingOrder_ReturnsFalse()
        {
            var removed = _service.RemoveOrder(NonExistingOrderId);

            Assert.False(removed);
        }

        /// <summary>
        /// Перевіряє, що видалення неіснуючого замовлення не викликає повернення товару на склад.
        /// </summary>
        [Fact]
        public void RemoveOrder_NonExistingOrder_DoesNotIncreaseStock()
        {
            _service.RemoveOrder(NonExistingOrderId);

            _inventoryMock.Verify(i => i.IncreaseStock(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        /// <summary>
        /// Перевіряє, що список замовлень спочатку порожній.
        /// </summary>
        [Fact]
        public void GetOrders_Initially_ReturnsEmptyCollection()
        {
            var orders = _service.GetOrders();

            Assert.Empty(orders);
        }

        /// <summary>
        /// Перевіряє, що після створення замовлення список замовлень не є порожнім.
        /// </summary>
        [Fact]
        public void GetOrders_AfterOrderCreated_ReturnsNonEmptyCollection()
        {
            SetupSuccessfulOrderDependencies();
            _service.CreateOrder(DefaultProduct, DefaultQuantity);

            var orders = _service.GetOrders();

            Assert.NotEmpty(orders);
        }

        /// <summary>
        /// Перевіряє, що після видалення замовлення його неможливо знайти у списку замовлень.
        /// </summary>
        [Fact]
        public void GetOrders_AfterOrderRemoved_DoesNotFindRemovedOrder()
        {
            SetupSuccessfulOrderDependencies();
            var order = _service.CreateOrder(DefaultProduct, DefaultQuantity);
            _service.RemoveOrder(order.Id);

            var found = _service.GetOrders().Find(o => o.Id == order.Id);

            Assert.Null(found);
        }
    }
}
