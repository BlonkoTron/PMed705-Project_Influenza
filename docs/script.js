const sections = document.querySelectorAll(".content-panel section[id]");
const links = document.querySelectorAll("#contents-nav a");
const observer = new IntersectionObserver((entries) => {
  entries.forEach((entry) => {
    if (!entry.isIntersecting) return;
    links.forEach((link) => link.classList.toggle(
      "current", link.getAttribute("href") === `#${entry.target.id}`
    ));
  });
}, { rootMargin: "-20% 0px -70% 0px" });
sections.forEach(section => observer.observe(section));
