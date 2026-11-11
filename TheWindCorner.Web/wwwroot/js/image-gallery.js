document.addEventListener("DOMContentLoaded", function () {

    document.querySelectorAll("[data-image-gallery]").forEach(function (gallery) {

        const slides = gallery.querySelectorAll("[data-gallery-slide]");
        const thumbnails = gallery.querySelectorAll("[data-gallery-index]");
        const prevButton = gallery.querySelector(".gallery-prev");
        const nextButton = gallery.querySelector(".gallery-next");
        const counter = gallery.querySelector(".gallery-counter");
        const main = gallery.querySelector(".gallery-main");

        if (slides.length <= 1) {
            return;
        }

        let currentIndex = 0;
        let touchStartX = 0;

        function showImage(index) {
            currentIndex = (index + slides.length) % slides.length;

            slides.forEach(function (slide, i) {
                slide.classList.toggle("active", i === currentIndex);
            });

            thumbnails.forEach(function (thumbnail, i) {
                const isActive = i === currentIndex;

                thumbnail.classList.toggle("active", isActive);
                thumbnail.setAttribute("aria-pressed", isActive);
            });

            if (counter) {
                counter.textContent = `${currentIndex + 1} / ${slides.length}`;
            }
        }

        thumbnails.forEach(function (thumbnail) {
            thumbnail.addEventListener("click", function () {
                showImage(Number(thumbnail.dataset.galleryIndex));
            });
        });

        prevButton?.addEventListener("click", function () {
            showImage(currentIndex - 1);
        });

        nextButton?.addEventListener("click", function () {
            showImage(currentIndex + 1);
        });

        main.addEventListener("touchstart", function (event) {
            touchStartX = event.changedTouches[0].screenX;
        }, { passive: true });

        main.addEventListener("touchend", function (event) {
            const touchEndX = event.changedTouches[0].screenX;
            const distance = touchStartX - touchEndX;

            if (Math.abs(distance) > 50) {
                showImage(currentIndex + (distance > 0 ? 1 : -1));
            }
        }, { passive: true });

    });

});