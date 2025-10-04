const canvas = document.createElement('canvas');
const ctx = canvas.getContext('2d');

const container = document.getElementById('fireworks-container');
container.appendChild(canvas);

canvas.width = window.innerWidth;
canvas.height = window.innerHeight;

window.addEventListener('resize', () => {
    canvas.width = window.innerWidth;
    canvas.height = window.innerHeight;
});

class Firework {
    constructor(x, y, colors) {
        this.x = x;
        this.y = y;
        this.particles = [];
        this.colors = colors;
        for (let i = 0; i < 50; i++) {
            this.particles.push(new Particle(this.x, this.y, this.colors));
        }
    }

    update() {
        this.particles = this.particles.filter(p => p.lifetime > 0);
        this.particles.forEach(p => p.update());
    }

    draw() {
        this.particles.forEach(p => p.draw());
    }
}

class Particle {
    constructor(x, y, colors) {
        this.x = x;
        this.y = y;
        this.speed = Math.random() * 4 + 1;
        this.angle = Math.random() * Math.PI * 2;
        this.radius = Math.random() * 3 + 1;
        this.color = colors[Math.floor(Math.random() * colors.length)];
        this.lifetime = Math.random() * 100 + 50;
    }

    update() {
        this.lifetime--;
        this.x += Math.cos(this.angle) * this.speed;
        this.y += Math.sin(this.angle) * this.speed;
        this.speed *= 0.98;
    }

    draw() {
        ctx.beginPath();
        ctx.arc(this.x, this.y, this.radius, 0, Math.PI * 2);
        ctx.fillStyle = this.color;
        ctx.fill();
    }
}

const fireworks = [];
const colors = ['#FF0000', '#FFFF00', '#00FF00', '#00FFFF', '#0000FF', '#FF00FF'];

/**
 * Animate the fireworks - Chạy hiệu ứng pháo hoa
 */
function animate() {
    ctx.fillStyle = 'rgba(255, 255, 255, 0.1)';
    ctx.fillRect(0, 0, canvas.width, canvas.height);

    fireworks.forEach(firework => {
        firework.update();
        firework.draw();
    });

    if (Math.random() < 0.05) {
        fireworks.push(new Firework(
            Math.random() * canvas.width,
            Math.random() * canvas.height / 2,
            colors
        ));
    }

    requestAnimationFrame(animate);
}
