using AutoMapper;
using BarberShop.DTO;
using BarberShop.Models;

namespace BarberShop.Configuration
{
    public class MapperConfig : Profile
    {

        public MapperConfig()
        {
            CreateMap<Treatment, TreatmentReadDTO>();
            CreateMap<TreatmentUpsertDTO, Treatment>();

            CreateMap<Barber, BarberReadDTO>();
            CreateMap<BarberUpsertDTO, Barber>();

            CreateMap<Customer, CustomerReadDTO>();
            CreateMap<CustomerUpsertDTO, Customer>();

            CreateMap<WorkingHours, WorkingHoursReadDTO>();
            CreateMap<WorkingHoursUpsertDTO, WorkingHours>();

            CreateMap<Appointment, AppointmentReadDTO>();
            CreateMap<AppointmentCreateDTO, Appointment>();

            CreateMap<TimeOff, TimeOffReadDTO>();
            CreateMap<TimeOffCreateDTO, TimeOff>();
        }
    }
}
