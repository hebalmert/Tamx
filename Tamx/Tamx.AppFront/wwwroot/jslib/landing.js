// Animaciones de la pagina publica
window.tamxLanding = (function () {
    let observer;

    return {
        reveal: function () {
            if (!('IntersectionObserver' in window)) return;

            observer ??= new IntersectionObserver(entries => {
                entries.filter(x => x.isIntersecting).forEach(x => {
                    x.target.classList.add('is-visible');
                    observer.unobserve(x.target);
                });
            }, { threshold: 0.12 });

            document.querySelectorAll('.lp-reveal:not([data-watch])').forEach(el => {
                el.setAttribute('data-watch', '');
                el.classList.add('is-hidden');
                observer.observe(el);
            });
        },

        scrollTo: function (id) {
            document.getElementById(id)?.scrollIntoView({ behavior: 'smooth', block: 'start' });
        }
    };
})();
