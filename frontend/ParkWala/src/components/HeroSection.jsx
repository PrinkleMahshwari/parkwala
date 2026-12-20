import { Link } from 'react-router-dom';
import heroCar from '../assets/hero-images/hero-car.svg';
import heroBike from '../assets/hero-images/hero-bike.svg';
import heroParkingSign from '../assets/hero-images/hero-parking-sign.svg';
import heroParkingBay from '../assets/hero-images/hero-parking-bay.svg';
import heroKarachiScene from '../assets/hero-images/hero-karachi-scene.svg';

export default function HeroSection() {
  return (
    <section className="pw-section pw-hero-wrap" id="hero">
      <div className="pw-container">
        <div className="parkwala-hero">
          <img src={heroKarachiScene} alt="Karachi skyline and road" className="hero-scene" />
          <img src={heroParkingBay} alt="Parking bay" className="hero-bay" />
          <img src={heroParkingSign} alt="Parking sign" className="hero-sign" />
          <img src={heroCar} alt="Car" className="hero-car" />
          <img src={heroBike} alt="Motorcycle" className="hero-bike" />

          <div className="pw-hero-overlay">
            <span className="pw-badge">Live App Coming Soon • Karachi</span>
            <h1 className="pw-heading-xl">Parking Sorted.</h1>
            <p>
              Web-based parking marketplace for Saddar, Clifton, and Gulshan-e-Iqbal — hourly,
              daily, and monthly spots with QR check-in.
            </p>
            <div className="pw-action-row" style={{ marginTop: 18 }}>
              <a href="#mockups" className="pw-btn pw-btn-green">View Design Screens</a>
              <Link to="/register" className="pw-btn pw-btn-outline">Get Started</Link>
            </div>
          </div>
        </div>
      </div>
    </section>
  );
}