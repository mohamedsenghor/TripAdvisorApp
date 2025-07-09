using AutoMapper;
using TripAdvisorApp.Application.DTOs;
using TripAdvisorApp.Domain.Entities;

namespace TripAdvisorApp.Application.MappingProfiles
{
    public class MappingProfile : Profile
    {
        public MappingProfile()
        {
            // --- User Mappings ---
            CreateMap<User, UserDto>().ReverseMap();

            CreateMap<CreateUserDto, User>()
                .ForMember(dest => dest.PasswordHash, opt => opt.Ignore())
                .ForMember(dest => dest.PasswordSalt, opt => opt.Ignore())
                .ForMember(dest => dest.RegistrationDate, opt => opt.Ignore())
                .ReverseMap();

            CreateMap<CreateAdminUserDto, User>()
                .ForMember(dest => dest.PasswordHash, opt => opt.Ignore())
                .ForMember(dest => dest.PasswordSalt, opt => opt.Ignore())
                .ForMember(dest => dest.RegistrationDate, opt => opt.Ignore())
                .ReverseMap();

            CreateMap<UpdateUserDto, User>()
                .ForMember(dest => dest.PasswordHash, opt => opt.Ignore())
                .ForMember(dest => dest.PasswordSalt, opt => opt.Ignore())
                .ForMember(dest => dest.RegistrationDate, opt => opt.Ignore())
                .ReverseMap();

            // --- Bien Mappings ---
            CreateMap<Bien, BienDto>()
                .ForMember(dest => dest.Media, opt => opt.MapFrom(src => src.Media)); // Map nested Media collection

            CreateMap<CreateBienDto, Bien>()
                .ForMember(dest => dest.IdOwnerUser, opt => opt.Ignore());

            CreateMap<UpdateBienDto, Bien>();

            // --- Annonce Mappings ---
            CreateMap<Annonce, AnnonceDto>()
                .ForMember(dest => dest.Bien, opt => opt.MapFrom(src => src.Bien)); // Map nested Bien if included

            CreateMap<CreateAnnonceDto, Annonce>()
                .ForMember(dest => dest.IdHostUser, opt => opt.Ignore()) // Host ID will be set by service
                .ForMember(dest => dest.CreationDate, opt => opt.Ignore()); // CreationDate set by service/DB

            CreateMap<UpdateAnnonceDto, Annonce>(); // AutoMapper can handle direct mapping for updates

            // --- Medium Mappings ---
            CreateMap<Medium, MediumDto>();

            CreateMap<CreateMediumDto, Medium>()
                .ForMember(dest => dest.UploadDate, opt => opt.Ignore()); // UploadDate set by service/DB

            // --- Reservation Mappings ---
            CreateMap<Reservation, ReservationDto>()
                .ForMember(dest => dest.Annonce, opt => opt.MapFrom(src => src.Annonce)) // Map nested Annonce
                .ForMember(dest => dest.GuestUser, opt => opt.MapFrom(src => src.GuestUser)); // Map nested GuestUser

            CreateMap<CreateReservationDto, Reservation>()
                .ForMember(dest => dest.IdGuestUser, opt => opt.Ignore()) // Guest User ID set by service
                .ForMember(dest => dest.StatutReservation, opt => opt.Ignore()) // Status set by service
                .ForMember(dest => dest.MontantTotal, opt => opt.Ignore()) // Total amount calculated by service
                .ForMember(dest => dest.ReservationDate, opt => opt.Ignore()); // Reservation date set by service

            // For updating only the status, map to existing entity
            CreateMap<UpdateReservationStatusDto, Reservation>()
                .ForMember(dest => dest.StatutReservation, opt => opt.MapFrom(src => src.NewStatut))
                .ForMember(dest => dest.IdReservation, opt => opt.Ignore()) // Id is from route, not updated in entity
                .ForAllMembers(opt => opt.Condition((src, dest, srcMember) => srcMember != null)); // Only map non-null properties (optional, for partial updates)
        }
    }
}
