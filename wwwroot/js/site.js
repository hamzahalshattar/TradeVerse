// Please see documentation at https://learn.microsoft.com/aspnet/core/client-side/bundling-and-minification
// for details on configuring this project to bundle and minify static web assets.

(function () {
    "use strict";

    // دالة لتفعيل تلميحات الأدوات (Tooltips) من Bootstrap في جميع أنحاء الموقع
    // مفيدة للأزرار التي تحتوي على أيقونات فقط
    function initializeTooltips() {
        var tooltipTriggerList = [].slice.call(document.querySelectorAll('[data-bs-toggle="tooltip"]'));
        var tooltipList = tooltipTriggerList.map(function (tooltipTriggerEl) {
            return new bootstrap.Tooltip(tooltipTriggerEl);
        });
    }

    // دالة لإظهار نافذة تأكيد قبل تنفيذ إجراء خطير (مثل الحذف)
    // يمكن استدعاؤها من أي زر حذف في الموقع
    function initializeDeleteConfirmation() {
        const deleteButtons = document.querySelectorAll('.btn-delete-confirm'); // نفترض أن أزرار الحذف لها هذا الكلاس
        deleteButtons.forEach(button => {
            button.addEventListener('click', function (event) {
                if (!confirm('هل أنت متأكد أنك تريد حذف هذا العنصر بشكل نهائي؟')) {
                    event.preventDefault();
                }
            });
        });
    }


    // يتم تنفيذ هذه الوظائف بعد تحميل محتوى الصفحة بالكامل
    document.addEventListener("DOMContentLoaded", function () {

        initializeTooltips();

        // يمكنك تفعيل هذه الدالة إذا أضفت الكلاس .btn-delete-confirm إلى أزرار الحذف
        // initializeDeleteConfirmation();

        console.log("TradeVerse custom scripts loaded.");
    });

})();
