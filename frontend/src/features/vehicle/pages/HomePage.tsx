
import { Link } from 'react-router-dom'
import {
  ArrowRight,
  BatteryCharging,
  CalendarDays,
  Car,
  CarFront,
  CircleParking,
  Compass,
  Fuel,
  Gauge,
  KeyRound,
  Map,
  MapPin,
  Navigation,
  Route,
  Search,
  ShieldCheck,
  Signpost,
  TrafficCone,
  Wrench,
} from 'lucide-react'

import heroCar from '../../../assets/hero-car.png'
import heroBackground from '../../../assets/hero-background.png'
import './homePage.css'

const rentalSteps = [
  {
    number: '01',
    title: 'Chọn xe',
    description: 'Tìm xe phù hợp với địa điểm và lịch thuê.',
    icon: CarFront,
  },
  {
    number: '02',
    title: 'Gửi yêu cầu',
    description: 'Xác minh tài khoản, nhận báo giá và chờ chủ xe chấp nhận.',
    icon: CalendarDays,
  },
  {
    number: '03',
    title: 'Bắt đầu chuyến đi',
    description: 'Thanh toán trước 40%, chuẩn bị tài sản bảo đảm và nhận xe theo lịch.',
    icon: KeyRound,
  },
]

// Floating automotive icons
const floatingIcons = [
  CarFront,
  KeyRound,
  Gauge,
  Fuel,
  Car,
  MapPin,
  Navigation,
  Route,
  CircleParking,
  Compass,
  BatteryCharging,
  CarFront,
  ShieldCheck,
  Wrench,
  Map,
  Signpost,
  TrafficCone,
  KeyRound,
  Car,
  Gauge,
  Fuel,
  Navigation,
  CarFront,
  Compass,
]

function FloatingIcons() {
  return (
    <div className="mr-floating-icons" aria-hidden="true">
      {floatingIcons.map((Icon, index) => (
        <span
          key={index}
          className={`mr-float-icon mr-float-${index + 1}`}
        >
          <Icon strokeWidth={1.4} />
        </span>
      ))}
    </div>
  )
}

export function HomePage() {
  return (
    <main className="mr-home">

      {/* Hero banner */}
      <section
        className="mr-home-hero"
        style={{
          backgroundImage: `linear-gradient(110deg, rgba(239,249,252,.88), rgba(225,244,250,.45)), url("${heroBackground}")`,
        }}
      >
        <FloatingIcons />

        <div className="mr-hero-inner">
          <div className="mr-hero-content">
            <h1>
              Thuê xe
              <span>tự lái.</span>
            </h1>

            <p>
              Tìm xe phù hợp với địa điểm,
              thời gian và nhu cầu của bạn.
            </p>

            <Link
              to="/vehicles"
              className="mr-hero-button"
            >
              <Search size={19} />
              Khám phá xe
              <ArrowRight size={19} />
            </Link>
          </div>

          <div className="mr-hero-visual">
            <img
              src={heroCar}
              alt="Mercedes-Benz G-Class"
              className="mr-hero-car"
              fetchPriority="high"
            />
          </div>
        </div>
      </section>

      {/* Rental instructions */}
      <section className="mr-rental-guide">
        <div className="mr-section-heading">
          <h2>Quy trình thuê xe</h2>

          <Link
            to="/vehicles"
            className="mr-section-link"
          >
            Tìm xe
            <ArrowRight size={18} />
          </Link>
        </div>

        <div className="mr-step-grid">
          {rentalSteps.map((step) => {
            const Icon = step.icon

            return (
              <article
                key={step.number}
                className="mr-step-card"
              >
                <div className="mr-step-top">
                  <div className="mr-step-icon">
                    <Icon strokeWidth={1.7} />
                  </div>

                  <span className="mr-step-number">
                    {step.number}
                  </span>
                </div>

                <h3>{step.title}</h3>
                <p>{step.description}</p>
              </article>
            )
          })}
        </div>
      </section>

    </main>
  )
}
