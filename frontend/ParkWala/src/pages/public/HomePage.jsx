import HeroSection from '../../components/HeroSection.jsx';
import JourneySection from '../../components/JourneySection.jsx';
import AboutSection from '../../components/AboutSection.jsx';
import TestimonialsSection from '../../components/TestimonialsSection.jsx';
import BackToTop from '../../components/BackToTop.jsx';

export default function HomePage() {
  return (
    <>
      <HeroSection />
      <JourneySection />
      <AboutSection />
      <TestimonialsSection />
      <BackToTop />
    </>
  );
}