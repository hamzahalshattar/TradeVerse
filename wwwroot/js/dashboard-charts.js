// دالة لإنشاء الرسم البياني للمنتجات الأكثر مبيعاً
function initializeTopProductsChart(productData) {
    // استخراج أسماء المنتجات والكميات المباعة
    const labels = productData.map(p => p.productName);
    const data = productData.map(p => p.totalQuantitySold);

    const ctx = document.getElementById('topProductsChart').getContext('2d');

    // تدرج لوني احترافي
    const gradient = ctx.createLinearGradient(0, 0, 0, 400);
    gradient.addColorStop(0, 'rgba(1, 180, 228, 0.6)');   // #01B4E4
    gradient.addColorStop(1, 'rgba(13, 37, 63, 0.6)');    // #0D253F

    const topProductsChart = new Chart(ctx, {
        type: 'bar', // نوع الرسم البياني: أعمدة
        data: {
            labels: labels,
            datasets: [{
                label: 'الكمية المباعة',
                data: data,
                backgroundColor: gradient, // استخدام التدرج اللوني
                borderColor: 'rgba(13, 37, 63, 1)',
                borderWidth: 1,
                borderRadius: 5,
                hoverBackgroundColor: 'rgba(1, 180, 228, 1)'
            }]
        },
        options: {
            responsive: true,
            maintainAspectRatio: false,
            scales: {
                y: {
                    beginAtZero: true,
                    ticks: {
                        // تأكد من أن الأرقام على المحور Y هي أعداد صحيحة فقط
                        precision: 0
                    }
                }
            },
            plugins: {
                legend: {
                    display: false // إخفاء التسمية التوضيحية (legend) لمظهر أنظف
                },
                tooltip: {
                    backgroundColor: '#0D253F',
                    titleFont: {
                        size: 16,
                        family: 'Cairo'
                    },
                    bodyFont: {
                        size: 14,
                        family: 'Cairo'
                    },
                    callbacks: {
                        label: function (context) {
                            return `الكمية: ${context.raw}`;
                        }
                    }
                }
            }
        }
    });
}
